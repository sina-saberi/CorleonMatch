using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.Policies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class GameAdmissionService(ApplicationDbContext db, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : IGameAdmissionService
{
    public async Task<GameAdmissionReceipt> CreateAsync(CreateGameAdmissionTicket command, AuthenticatedUser host, CancellationToken token)
    {
        if (!ValidGameId(command.GameId)) throw new ArgumentException("Invalid game identity.");
        var run = await db.Set<TournamentRun>().FindAsync([command.RunId], token) ?? throw new KeyNotFoundException();
        var tournament = await db.Set<Tournament>().FindAsync([run.TournamentId], token) ?? throw new KeyNotFoundException();
        if (run.OwnerUserId != host.Id || !host.CanManageAgentTournament(tournament.HostUserId))
            throw new UnauthorizedAccessException();
        if (!CanLink(run, command.MapIndex, tournament.Kind) || tournament.Status != TournamentStatus.Ongoing || tournament.IsArchived ||
            await db.ConnectedAccounts.AnyAsync(a => a.Provider == ConnectedAccountProvider.LanGame && a.ExternalId == command.GameId, token))
            throw new InvalidOperationException("Game admission is unavailable.");
        var mapId = tournament.Maps.OrderBy(m => m.Order).ElementAt(command.MapIndex).Id;
        var readyIds = tournament.Participants.Where(p => p.Status == ParticipantStatus.Ready).Select(p => p.UserId).ToArray();
        if (!await db.Set<MatchPlayer>().AnyAsync(p => p.TournamentId == tournament.Id && readyIds.Contains(p.UserId) &&
            !p.IsBot && p.SteamId64 == null && db.Set<MapMatch>().Any(m => m.Id == p.MapMatchId && m.TournamentMapId == mapId), token))
            throw new InvalidOperationException("No unlinked playing slot is available.");
        var ticket = await db.Set<GameAdmissionTicket>().SingleOrDefaultAsync(t => t.RunId == run.Id && t.MapIndex == run.MapIndex && t.GameId == command.GameId, token);
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var hash = Hash(raw);
        var expires = DateTime.UtcNow.AddMinutes(3);
        if (ticket is null) db.Add(GameAdmissionTicket.Create(run.Id, run.MapIndex, command.GameId, hash, expires));
        else ticket.Renew(hash, expires);
        await db.SaveChangesAsync(token);
        return new(raw);
    }

    public async Task<GameAdmissionResult> CompleteAsync(CompleteGameAdmission command, CancellationToken token)
    {
        if (command.Ticket is not { Length: 48 } || !command.Ticket.All(char.IsAsciiHexDigit) ||
            string.IsNullOrWhiteSpace(command.UserName) || command.UserName.Length > 256 || string.IsNullOrEmpty(command.Password) || command.Password.Length > 256)
            return new(false);
        var hash = Hash(command.Ticket);
        var ticket = await db.Set<GameAdmissionTicket>().SingleOrDefaultAsync(t => t.TokenHash == hash, token);
        if (ticket is null || !ticket.CanAttempt(DateTime.UtcNow)) return new(false);
        ticket.Attempt();
        await db.SaveChangesAsync(token); // Reserve the attempt before checking a password.
        var run = await db.Set<TournamentRun>().FindAsync([ticket.RunId], token);
        if (run is null || !await CanLinkAsync(run, ticket.MapIndex, token)) return new(false);
        var user = await users.FindByNameAsync(command.UserName.Trim());
        if (user is null || user.IsDisabled || user.TwoFactorEnabled || !(await signIn.CheckPasswordSignInAsync(user, command.Password, true)).Succeeded)
            return new(false);
        // The active map and eligible roster are checked again after the credential check.
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, token);
        ticket = await db.Set<GameAdmissionTicket>().SingleOrDefaultAsync(t => t.TokenHash == hash, token);
        if (ticket is null || ticket.ExpiresDate.ToDateTime(ticket.ExpiresTime, DateTimeKind.Utc) <= DateTime.UtcNow) return new(false);
        run = await db.Set<TournamentRun>().FindAsync([ticket.RunId], token);
        if (run is null || !await CanLinkAsync(run, ticket.MapIndex, token)) return new(false);
        var currentUser = await users.FindByIdAsync(user.Id);
        if (currentUser is null || currentUser.IsDisabled || currentUser.TwoFactorEnabled || currentUser.SecurityStamp != user.SecurityStamp) return new(false);
        var result = await BindAsync(db, users, currentUser, run, ticket.GameId, token);
        if (!result.Linked) return result;
        db.Remove(ticket);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return result;
    }

    internal static async Task<GameAdmissionResult> BindAsync(ApplicationDbContext db, UserManager<ApplicationUser> users,
        ApplicationUser user, TournamentRun run, string gameId, CancellationToken token, bool allowRelink = false)
    {
        if (user.IsDisabled || user.TwoFactorEnabled) return new(false);
        var currentUser = user;
        var actor = await IdentityService.DescribeAsync(currentUser, users, db);
        if (!actor.HasPermission(Permissions.Tournaments.Participate)) return new(false);
        var tournament = await db.Set<Tournament>().FindAsync([run.TournamentId], token);
        if (tournament is null || tournament.Status != TournamentStatus.Ongoing || tournament.IsArchived ||
            !CanLink(run, run.MapIndex, tournament.Kind)) return new(false);
        var participant = tournament.Participants.SingleOrDefault(p => p.UserId == user.Id && p.Status == ParticipantStatus.Ready);
        if (participant is null || !tournament.TeamMembers.Any(m => m.ParticipantId == participant.Id)) return new(false);
        var links = await db.ConnectedAccounts.Where(a => a.Provider == ConnectedAccountProvider.LanGame &&
            (a.UserId == user.Id || a.ExternalId == gameId)).ToListAsync(token);
        var existing = links.SingleOrDefault(a => a.UserId == user.Id);
        if (links.Any(a => a.UserId != user.Id) || (!allowRelink && existing is not null)) return new(false);
        var currentAndFuture = tournament.Maps.OrderBy(m => m.Order).Skip(run.MapIndex).Select(m => m.Id).ToArray();
        var mapIds = await db.Set<MapMatch>().Where(m => m.TournamentId == tournament.Id && currentAndFuture.Contains(m.TournamentMapId)).Select(m => m.Id).ToArrayAsync(token);
        var snapshots = await db.Set<MatchPlayer>().Where(p => p.UserId == user.Id && mapIds.Contains(p.MapMatchId)).ToListAsync(token);
        if (snapshots.Count != currentAndFuture.Length || snapshots.Any(p => p.IsBot || (!allowRelink && p.SteamId64 is not null)) ||
            await db.Set<MatchPlayer>().AnyAsync(p => p.UserId != user.Id && mapIds.Contains(p.MapMatchId) && p.SteamId64 == gameId, token))
            return new(false);
        foreach (var snapshot in snapshots) snapshot.SetGameIdentity(gameId);
        run.ConfirmGameAdmission(run.MapIndex, tournament.Kind);
        var now = DateTime.UtcNow;
        var date = DateOnly.FromDateTime(now);
        var time = TimeOnly.FromDateTime(now);
        if (existing is null) db.ConnectedAccounts.Add(ConnectedAccount.LinkLanGame(user.Id, gameId, date, time));
        else existing.RelinkLanGame(gameId, date, time);
        db.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Configured, AuditResource.Player, actor.Id, actor.Name,
            safeAfterJson: "{\"GameIdentityLinked\":true}"));
        return new(true, user.Id, tournament.Id);
    }

    private async Task<bool> CanLinkAsync(TournamentRun run, int mapIndex, CancellationToken token)
    {
        var tournament = await db.Set<Tournament>().FindAsync([run.TournamentId], token);
        return tournament is not null && CanLink(run, mapIndex, tournament.Kind);
    }

    internal static bool CanLink(TournamentRun run, int mapIndex, SessionKind kind = SessionKind.Tournament) =>
        run.ActiveSlot == 1 && run.MapIndex == mapIndex &&
        (run.Phase is "Prepared" or "Warmup" || (kind != SessionKind.Tournament && run.Phase is "Live" or "Paused"));
    private static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    internal static bool ValidGameId(string id) => id is { Length: 17 } && ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value) &&
        value > 76561197960265728UL && value <= 76561197960265728UL + uint.MaxValue && id == value.ToString(CultureInfo.InvariantCulture);
}
