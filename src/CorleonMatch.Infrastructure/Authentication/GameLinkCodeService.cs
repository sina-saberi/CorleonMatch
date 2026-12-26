using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Globalization;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Authentication;

// Reuses Identity's existing token store. Only a verifier, expiry and security
// stamp are stored; the displayed code is returned once and never persisted.
public sealed class GameLinkCodeService(ApplicationDbContext db, UserManager<ApplicationUser> users) : IGameLinkCodeService
{
    internal const string Provider = "CorleonMatch.GameLink";
    private sealed record Metadata(DateOnly ExpiresDate, TimeOnly ExpiresTime, string? SecurityStamp);

    public async Task<GameLinkCodeReceipt> CreateAsync(AuthenticatedUser actor, CancellationToken token)
    {
        if (!actor.HasPermission(Permissions.Tournaments.Participate)) throw new UnauthorizedAccessException();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, token);
        var user = await users.FindByIdAsync(actor.Id) ?? throw new UnauthorizedAccessException();
        if (user.IsDisabled || user.TwoFactorEnabled) throw new UnauthorizedAccessException();
        if (await db.ConnectedAccounts.AnyAsync(a => a.UserId == actor.Id && a.Provider == ConnectedAccountProvider.LanGame, token))
            throw new InvalidOperationException("Game account is already linked.");
        var prior = await db.Set<IdentityUserToken<string>>().Where(t => t.UserId == actor.Id && t.LoginProvider == Provider).ToArrayAsync(token);
        db.RemoveRange(prior);
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
        var expiry = DateTime.UtcNow.AddMinutes(20);
        var metadata = new Metadata(DateOnly.FromDateTime(expiry), TimeOnly.FromDateTime(expiry), user.SecurityStamp);
        db.Add(new IdentityUserToken<string> { UserId = actor.Id, LoginProvider = Provider,
            Name = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(code))).ToLowerInvariant(),
            Value = JsonSerializer.Serialize(metadata) });
        db.Add(AuditLog.Record(actor.Id, actor.Name, AuditAction.Configured, AuditResource.Player, actor.Id, actor.Name,
            safeAfterJson: "{\"GameLinkCodeCreated\":true}"));
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return new(code, metadata.ExpiresDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), metadata.ExpiresTime.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture));
    }

    public async Task<GameAdmissionResult> RedeemAsync(RedeemGameLinkCode command, AuthenticatedUser host, CancellationToken token)
    {
        if (!GameAdmissionService.ValidGameId(command.GameId) || command.Proof is not { Length: 64 } || !command.Proof.All(char.IsAsciiHexDigit)) return new(false);
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, token);
        var run = await db.Set<TournamentRun>().FindAsync([command.RunId], token) ?? throw new KeyNotFoundException();
        var tournament = await db.Set<Tournament>().FindAsync([run.TournamentId], token) ?? throw new KeyNotFoundException();
        if (run.OwnerUserId != host.Id || !host.CanManageAgentTournament(tournament.HostUserId)) throw new UnauthorizedAccessException();
        if (!GameAdmissionService.CanLink(run, command.MapIndex, tournament.Kind)) return new(false);
        var now = DateTime.UtcNow;
        var attempts = await db.Set<GameAdmissionTicket>().SingleOrDefaultAsync(t => t.RunId == run.Id && t.MapIndex == run.MapIndex && t.GameId == command.GameId, token);
        if (attempts is null)
        {
            attempts = GameAdmissionTicket.Create(run.Id, run.MapIndex, command.GameId,
                Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), now.AddMinutes(20));
            db.Add(attempts);
        }
        else if (attempts.ExpiresDate.ToDateTime(attempts.ExpiresTime, DateTimeKind.Utc) <= now)
            attempts.Renew(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), now.AddMinutes(20));
        if (!attempts.CanAttempt(now)) return new(false);
        attempts.Attempt();
        var proof = command.Proof.ToLowerInvariant();
        var stored = await db.Set<IdentityUserToken<string>>().SingleOrDefaultAsync(t => t.LoginProvider == Provider && t.Name == proof, token);
        var result = new GameAdmissionResult(false);
        if (stored?.Value is { } value)
        {
            var metadata = JsonSerializer.Deserialize<Metadata>(value);
            var user = await users.FindByIdAsync(stored.UserId);
            if (metadata is not null && metadata.ExpiresDate.ToDateTime(metadata.ExpiresTime, DateTimeKind.Utc) > now &&
                user is not null && user.SecurityStamp == metadata.SecurityStamp)
                result = await GameAdmissionService.BindAsync(db, users, user, run, command.GameId, token);
            if (result.Linked) db.Remove(stored);
        }
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return result;
    }
}
