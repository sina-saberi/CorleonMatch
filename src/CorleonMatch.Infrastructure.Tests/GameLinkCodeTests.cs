using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

[Collection("Account and admission")]
public sealed class GameLinkCodeTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task CodesExpireReplaceAndConsumeOnceWithoutChangingPriorMaps()
    {
        // A dedicated schema avoids touching prior test runs or their active-slot
        // records in the shared *_test database. No production database is used.
        var schema = "game_link_" + Guid.NewGuid().ToString("N");
        await using (var setup = new NpgsqlConnection(fixture.ConnectionString))
        {
            await setup.OpenAsync();
            await using var command = new NpgsqlCommand("CREATE SCHEMA \"" + schema + "\"", setup);
            await command.ExecuteNonQueryAsync();
        }
        var connection = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { SearchPath = schema };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:Default"] = connection.ConnectionString }).Build();
        using var host = Host.CreateDefaultBuilder().ConfigureServices(services => services.AddInfrastructure(configuration)).Build();
        await IdentitySetup.InitializeAsync(host.Services, configuration);
        var admin = new AuthenticatedUser("test-administrator", "Administrator", [SystemRoles.Administrator]);
        string hostId, playerId, outsiderId;
        Guid runId, firstMap, lastMap;
        using (var scope = host.Services.CreateScope())
        {
            var accounts = scope.ServiceProvider.GetRequiredService<IPlayerAccountService>();
            hostId = (await accounts.CreateAsync("Host", "code-host", null, SystemRoles.Player, admin, default)).Id;
            playerId = (await accounts.CreateAsync("Player", "code-player", null, SystemRoles.Player, admin, default)).Id;
            outsiderId = (await accounts.CreateAsync("Outsider", "code-outsider", null, SystemRoles.Player, admin, default)).Id;
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var id in new[] { hostId, playerId, outsiderId })
            {
                var user = (await userManager.FindByIdAsync(id))!;
                user.MustChangePassword = false;
                Assert.True((await userManager.UpdateAsync(user)).Succeeded);
            }
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tournament = Tournament.Create(hostId, "Link code test", "", DateOnly.FromDateTime(DateTime.UtcNow), new(12, 0), ["de_dust2", "de_nuke"]);
            tournament.Join(hostId); tournament.ConfirmParticipation(hostId);
            tournament.Join(playerId); tournament.ConfirmParticipation(playerId);
            tournament.Start(hostId, false);
            db.Add(tournament);
            await db.SaveChangesAsync();
            await scope.ServiceProvider.GetRequiredService<MatchRosterSnapshot>().FreezeAsync(tournament, default);
            var run = TournamentRun.Claim(Guid.NewGuid(), tournament.Id, hostId);
            run.Observe("Warmup", 0, 1, 0, 0, "", "[]");
            run.Observe("Live", 0, 2, 0, 0, "", "[]");
            run.Observe("MapComplete", 0, 3, tournament.Configuration.Rounds, 0, "", "[]");
            run.Observe("Warmup", 1, 4, 0, 0, "", "[]");
            db.Add(run);
            await db.SaveChangesAsync();
            runId = run.Id;
            firstMap = tournament.Maps.OrderBy(m => m.Order).First().Id;
            lastMap = tournament.Maps.OrderBy(m => m.Order).Last().Id;
        }
        var player = new AuthenticatedUser(playerId, "Player", [SystemRoles.Player]);
        var owner = new AuthenticatedUser(hostId, "Host", [SystemRoles.Player]);
        var outsider = new AuthenticatedUser(outsiderId, "Outsider", [SystemRoles.Player]);
        const string gameId = "76561198012345678";
        async Task<GameLinkCodeReceipt> Issue(AuthenticatedUser actor)
        {
            using var scope = host.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IGameLinkCodeService>().CreateAsync(actor, default);
        }
        async Task<GameAdmissionResult> Redeem(string code, AuthenticatedUser? actor = null, int mapIndex = 1, string id = gameId)
        {
            using var scope = host.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IGameLinkCodeService>().RedeemAsync(
                new(runId, mapIndex, id, Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(code)))), actor ?? owner, default);
        }
        var first = await Issue(player);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Issue(new AuthenticatedUser(playerId, "No grants", [])));
        Assert.Equal(24, first.Code.Length);
        var expiry = DateOnly.Parse(first.ExpiresDate).ToDateTime(TimeOnly.Parse(first.ExpiresTime), DateTimeKind.Utc);
        Assert.InRange(expiry - DateTime.UtcNow, TimeSpan.FromMinutes(19), TimeSpan.FromMinutes(20));
        var second = await Issue(player);
        Assert.NotEqual(first.Code, second.Code);
        Assert.DoesNotContain(second.Code, second.ToString());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Redeem(second.Code, outsider));
        Assert.False((await Redeem(first.Code)).Linked);
        Assert.False((await Redeem(second.Code, mapIndex: 0)).Linked);
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.Set<IdentityUserToken<string>>().SingleAsync(t => t.UserId == playerId);
            Assert.DoesNotContain(second.Code, stored.Value!);
            var metadata = JsonNode.Parse(stored.Value!)!;
            metadata["ExpiresDate"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd");
            stored.Value = metadata.ToJsonString();
            await db.SaveChangesAsync();
        }
        Assert.False((await Redeem(second.Code)).Linked);
        var outsiderCode = await Issue(outsider);
        Assert.False((await Redeem(outsiderCode.Code)).Linked);
        var staleStamp = await Issue(player);
        using (var scope = host.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await manager.UpdateSecurityStampAsync((await manager.FindByIdAsync(playerId))!)).Succeeded);
        }
        Assert.False((await Redeem(staleStamp.Code, id: "76561198012345680")).Linked);
        var current = await Issue(player);
        // Five failed attempts lock this observed game identity for the window.
        const string blockedGame = "76561198012345679";
        for (var index = 0; index < 5; index++) Assert.False((await Redeem(first.Code, id: blockedGame)).Linked);
        Assert.False((await Redeem(current.Code, id: blockedGame)).Linked);
        async Task<bool> CompetingRedemption()
        {
            try { return (await Redeem(current.Code)).Linked; }
            catch (DbUpdateException) { return false; }
            catch (NpgsqlException) { return false; }
            catch (InvalidOperationException error) when (error.InnerException is DbUpdateException or NpgsqlException) { return false; }
        }
        var competing = await Task.WhenAll(CompetingRedemption(), CompetingRedemption());
        Assert.Single(competing, linked => linked);
        Assert.False((await Redeem(current.Code)).Linked);
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.Set<IdentityUserToken<string>>().AnyAsync(t => t.UserId == playerId));
            var snapshots = await db.Set<MatchPlayer>().Where(p => p.UserId == playerId).ToArrayAsync();
            var maps = await db.Set<MapMatch>().ToArrayAsync();
            Assert.Null(snapshots.Single(p => maps.Single(m => m.Id == p.MapMatchId).TournamentMapId == firstMap).SteamId64);
            Assert.Equal(gameId, snapshots.Single(p => maps.Single(m => m.Id == p.MapMatchId).TournamentMapId == lastMap).SteamId64);
            Assert.Single(await db.ConnectedAccounts.Where(a => a.UserId == playerId).ToArrayAsync());
        }
        const string replacementGameId = "76561198012345683";
        var replacement = await Issue(player);
        Assert.True((await Redeem(replacement.Code, id: replacementGameId)).Linked);
        Assert.False((await Redeem(replacement.Code, id: gameId)).Linked);
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var account = await db.ConnectedAccounts.SingleAsync(a => a.UserId == playerId);
            Assert.Equal(replacementGameId, account.ExternalId);
            Assert.False(await db.ConnectedAccounts.AnyAsync(a => a.ExternalId == gameId));
            var snapshots = await db.Set<MatchPlayer>().Where(p => p.UserId == playerId).ToArrayAsync();
            var maps = await db.Set<MapMatch>().ToArrayAsync();
            Assert.Null(snapshots.Single(p => maps.Single(m => m.Id == p.MapMatchId).TournamentMapId == firstMap).SteamId64);
            Assert.Equal(replacementGameId, snapshots.Single(p => maps.Single(m => m.Id == p.MapMatchId).TournamentMapId == lastMap).SteamId64);
        }
        foreach (var (kind, actor, lateGameId) in new[]
        {
            (SessionKind.Casual, outsider, "76561198012345681"),
            (SessionKind.Deathmatch, owner, "76561198012345682")
        })
        {
            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var prior = await db.Set<TournamentRun>().FindAsync(runId);
                prior!.Observe("Stopped", prior.MapIndex, prior.Sequence + 1, prior.Alpha, prior.Bravo, "", prior.ResultsJson);
                var previousTournament = await db.Set<Tournament>().FindAsync(prior.TournamentId);
                previousTournament!.Abort(hostId, false);
                await db.SaveChangesAsync();
                var standalone = Tournament.CreateCasual(hostId, "Late joining", "de_dust2", kind, "", new(), 10, []);
                foreach (var id in new[] { hostId, outsiderId }) { standalone.Join(id); standalone.SetReady(id, true); }
                standalone.AssignTeams(hostId, false, [hostId], [outsiderId]);
                standalone.Start(hostId, false);
                db.Add(standalone);
                await db.SaveChangesAsync();
                await scope.ServiceProvider.GetRequiredService<MatchRosterSnapshot>().FreezeAsync(standalone, default);
                var liveRun = TournamentRun.Claim(Guid.NewGuid(), standalone.Id, hostId);
                liveRun.Observe(kind == SessionKind.Casual ? "Live" : "Paused", 0, 1, 0, 0, "", "[]");
                db.Add(liveRun);
                await db.SaveChangesAsync();
                runId = liveRun.Id;
            }
            var lateCode = await Issue(actor);
            Assert.False((await Redeem(lateCode.Code, mapIndex: 0, id: replacementGameId)).Linked);
            Assert.True((await Redeem(lateCode.Code, mapIndex: 0, id: lateGameId)).Linked);
            using var verification = host.Services.CreateScope();
            var database = verification.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var active = await database.Set<TournamentRun>().FindAsync(runId);
            var snapshot = await database.Set<MatchPlayer>().SingleAsync(p => p.TournamentId == active!.TournamentId && p.UserId == actor.Id);
            Assert.Equal(lateGameId, snapshot.SteamId64);
            Assert.False((await Redeem(lateCode.Code, mapIndex: 0, id: lateGameId)).Linked);
        }
    }
}
