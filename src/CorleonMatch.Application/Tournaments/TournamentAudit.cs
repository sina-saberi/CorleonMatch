using System.Text.Json;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Audit.Entities;
using CorleonMatch.Domain.Audit.Enums;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Tournaments;

internal static class TournamentAudit
{
    public static string Snapshot(Tournament tournament) => JsonSerializer.Serialize(new
    {
        tournament.Name, Status = tournament.Status.ToString(), tournament.IsArchived, tournament.HostUserId,
        tournament.ScheduledDate, tournament.ScheduledTime, tournament.Capacity,
        tournament.Kind, tournament.DeathmatchMinutes, tournament.RandomSpawns, tournament.FreeForAll, tournament.Configuration, tournament.RestrictedWeapons,
        MapCount = tournament.Maps.Count,
        Maps = tournament.Maps.OrderBy(m => m.Order).Take(64).Select(m => m.MapName),
        Participants = tournament.Participants.Where(p => p.Status != ParticipantStatus.Withdrawn).Select(p => new { p.UserId, Status = p.Status.ToString() }),
        Teams = tournament.TeamMembers.Select(m => new { m.ParticipantId, m.TeamId })
    });

    public static AuditLog Record(AuthenticatedUser actor, Tournament tournament, AuditAction action, string? before = null) =>
        AuditLog.Record(actor.Id, actor.Name, action, AuditResource.Tournament, tournament.Id.ToString(),
            tournament.Name, before, Snapshot(tournament));
}
