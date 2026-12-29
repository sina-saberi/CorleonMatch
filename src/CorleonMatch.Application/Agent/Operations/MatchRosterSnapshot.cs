using System.Text.Json;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Players;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Operations;

public sealed class MatchRosterSnapshot(
    IRepository<MapMatch> maps, IRepository<MatchPlayer> players,
    IRepository<Player> identities, IRepository<ConnectedAccount> accounts)
{
    public async Task FreezeAsync(Tournament tournament, CancellationToken token)
    {
        var roster = (from p in tournament.Participants
                      where p.Status == ParticipantStatus.Ready
                      join m in tournament.TeamMembers on p.Id equals m.ParticipantId
                      select new { Participant = p, m.TeamId }).ToArray();
        var ids = roster.Select(x => x.Participant.UserId).ToArray();
        var names = await identities.ListAsync(x => ids.Contains(x.Id), x => x,
            q => q.OrderBy(x => x.Id), 0, Math.Max(1, ids.Length), token);
        var links = await accounts.ListAsync(x => ids.Contains(x.UserId) && x.Provider == ConnectedAccountProvider.LanGame,
            x => x, q => q.OrderBy(x => x.Id), 0, Math.Max(1, ids.Length), token);
        foreach (var map in tournament.Maps.OrderBy(x => x.Order))
        {
            if (await maps.CountAsync(x => x.TournamentId == tournament.Id && x.TournamentMapId == map.Id, token) != 0)
                throw new InvalidOperationException("A match snapshot already exists for this map.");
            var match = new MapMatch { TournamentId = tournament.Id, TournamentMapId = map.Id,
                MapName = map.MapName, SettingsJson = SerializeSettings(tournament) };
            maps.Add(match);
            foreach (var member in roster)
            {
                var p = member.Participant;
                var identity = names.Single(x => x.Id == p.UserId);
                var steam = identity.IsBot ? null : links.SingleOrDefault(x => x.UserId == p.UserId)?.ExternalId;
                players.Add(new MatchPlayer { MapMatchId = match.Id, TournamentId = tournament.Id,
                    TournamentParticipantId = p.Id, TournamentTeamId = member.TeamId,
                    UserId = p.UserId, DisplayName = identity.DisplayName, IsBot = identity.IsBot,
                    SteamId64 = steam is { Length: 17 } && steam.All(char.IsAsciiDigit) ? steam : null });
            }
        }
    }
    internal static string SerializeSettings(Tournament tournament) => JsonSerializer.Serialize(new
    {
        tournament.Configuration.Rounds, tournament.Configuration.SwitchAfter,
        tournament.Configuration.RoundTime, tournament.Configuration.BuyTime,
        tournament.Configuration.FreezeTime, tournament.Configuration.BombTime,
        tournament.Configuration.StartMoney, tournament.Configuration.FriendlyFire,
        kind = tournament.Kind.ToString(), tournament.FreeForAll
    }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

}
