using System.Text.Json;
using System.Text.RegularExpressions;
using CorleonMatch.Domain.Matches.Entities;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class SourceServerEvidenceDecoder
{
    private static readonly Regex Identity = new(
        @"CORLEON_ID\s+run=(?<run>\S+)\s+app=(?<app>\S+)\s+userid=(?<userid>\d+)\s+bot=(?<bot>\d+)\s+team=(?<team>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex Round = new(
        @"CORLEON_ROUND\s+run=(?<run>\S+)\s+map=(?<map>\d+)\s+seq=(?<seq>\d+)\s+alpha=(?<alpha>\d+)\s+bravo=(?<bravo>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex Phase = new(
        @"CORLEON\s+run=(?<run>\S+)\s+map=(?<map>\d+)\s+seq=(?<seq>\d+)\s+phase=(?<phase>\S+)\s+alpha=(?<alpha>\d+)\s+bravo=(?<bravo>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public sealed record PlayerSession(int UserId, string PlayerUserId, int InitialGameTeam, bool IsBot, bool AdmissionEvidence);
    public sealed record RoundScore(int Sequence, int Alpha, int Bravo);
    public sealed record FinalState(string Phase, int Alpha, int Bravo);

    public Dictionary<int, PlayerSession> Players { get; } = [];
    public List<RoundScore> Rounds { get; } = [];
    public List<FinalState> FinalStates { get; } = [];
    public int InvalidLines { get; private set; }

    public void ReadRosterEvidence(string text, IReadOnlyCollection<MatchPlayer> roster)
    {
        foreach (var line in text.Split('\n'))
        {
            var marker = line.IndexOf("CM_PLAYER ", StringComparison.Ordinal);
            if (marker < 0) continue;
            try
            {
                using var json = JsonDocument.Parse(line[(marker + 10)..].Trim());
                var root = json.RootElement;
                var app = root.GetProperty("playerId").GetString()!;
                var userId = root.GetProperty("userId").GetInt32();
                var team = root.GetProperty("team").GetInt32();
                var bot = root.GetProperty("bot").GetBoolean();
                if (team is not (2 or 3) || !roster.Any(x => x.UserId == app)) { InvalidLines++; continue; }
                if (Players.TryGetValue(userId, out var previous))
                {
                    if (previous.PlayerUserId != app) InvalidLines++;
                    continue; // Preserve the first admission team; the roster command runs after the side switch.
                }
                Players[userId] = new(userId, app, team, bot, false);
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException)
            { InvalidLines++; }
        }
    }

    public void Read(string text, Guid runId, int mapIndex, IReadOnlyCollection<MatchPlayer> roster)
    {
        foreach (var line in text.Split('\n'))
        {
            var identity = Identity.Match(line);
            if (identity.Success)
            {
                if (!Guid.TryParse(identity.Groups["run"].Value, out var run) || run != runId ||
                    !int.TryParse(identity.Groups["userid"].Value, out var userId) ||
                    !int.TryParse(identity.Groups["team"].Value, out var team) || team is not (2 or 3) ||
                    !int.TryParse(identity.Groups["bot"].Value, out var bot))
                { InvalidLines++; continue; }

                var playerUserId = identity.Groups["app"].Value;
                if (!roster.Any(x => x.UserId == playerUserId))
                { InvalidLines++; continue; }
                if (Players.TryGetValue(userId, out var old))
                {
                    if (old.PlayerUserId != playerUserId) InvalidLines++;
                    continue;
                }
                Players[userId] = new(userId, playerUserId, team, bot != 0, true);
                continue;
            }

            var round = Round.Match(line);
            if (round.Success)
            {
                if (!Guid.TryParse(round.Groups["run"].Value, out var run) || run != runId ||
                    !int.TryParse(round.Groups["map"].Value, out var index) || index != mapIndex ||
                    !int.TryParse(round.Groups["seq"].Value, out var sequence) ||
                    !int.TryParse(round.Groups["alpha"].Value, out var alpha) ||
                    !int.TryParse(round.Groups["bravo"].Value, out var bravo))
                { InvalidLines++; continue; }
                var existing = Rounds.SingleOrDefault(x => x.Sequence == sequence);
                if (existing is not null)
                {
                    if (existing.Alpha != alpha || existing.Bravo != bravo) InvalidLines++;
                    continue;
                }
                Rounds.Add(new(sequence, alpha, bravo));
                continue;
            }

            var phase = Phase.Match(line);
            if (phase.Success && Guid.TryParse(phase.Groups["run"].Value, out var phaseRun) && phaseRun == runId &&
                int.TryParse(phase.Groups["map"].Value, out var phaseMap) && phaseMap == mapIndex &&
                int.TryParse(phase.Groups["alpha"].Value, out var phaseAlpha) &&
                int.TryParse(phase.Groups["bravo"].Value, out var phaseBravo))
                FinalStates.Add(new(phase.Groups["phase"].Value, phaseAlpha, phaseBravo));
        }
    }

    public bool TryGetRoster(IReadOnlyCollection<MatchPlayer> roster, out Dictionary<int, MatchPlayer> resolved)
    {
        resolved = [];
        foreach (var session in Players.Values)
        {
            var player = roster.SingleOrDefault(x => x.UserId == session.PlayerUserId);
            if (player is null) return false;
            resolved[session.UserId] = player;
        }
        var mappedPlayers = resolved.Values.ToArray();
        return roster.Count > 0 && roster.All(p => mappedPlayers.Any(x => x.Id == p.Id));
    }
}
