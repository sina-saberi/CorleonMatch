using System.Text.Json;
using System.Text.RegularExpressions;
using CorleonMatch.Domain.Matches.Entities;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class SourceServerEvidenceDecoder
{
    private static readonly Regex Identity = new(
        @"CORLEON_ID\s+run=(?<run>\S+)\s+app=(?<app>\S+)\s+userid=(?<userid>\d+)\s+bot=(?<bot>\d+)\s+team=(?<team>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    private static readonly Regex Round = new(
        @"CORLEON_ROUND\s+run=(?<run>\S+)\s+map=(?<map>\d+)\s+seq=(?<seq>\d+)\s+alpha=(?<alpha>\d+)\s+bravo=(?<bravo>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    private static readonly Regex Phase = new(
        @"CORLEON\s+run=(?<run>\S+)\s+map=(?<map>\d+)\s+seq=(?<seq>\d+)\s+phase=(?<phase>\S+)\s+alpha=(?<alpha>\d+)\s+bravo=(?<bravo>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public sealed record PlayerSession(
        int UserId,
        string PlayerUserId,
        int InitialGameTeam,
        bool IsBot, 
        bool AdmissionEvidence
    );

    public sealed record RoundScore(
        int Sequence, 
        int Alpha, 
        int Bravo
    );

    public sealed record FinalState(
        string Phase, 
        int Alpha, 
        int Bravo
    );

    public sealed record SideObservation(
        int UserId, 
        int GameTeam, 
        int CompletedRounds
    );

    public Dictionary<int, PlayerSession> Players { get; } = [];
    public List<SideObservation> SideObservations { get; } = [];
    private int CompletedRounds => Rounds.Count == 0 ? 0 : Rounds.Max(x => x.Alpha + x.Bravo);
    public List<RoundScore> Rounds { get; } = [];
    public List<FinalState> FinalStates { get; } = [];
    public int InvalidLines { get; private set; }
    public int InvalidIdentityLines { get; private set; }
    private bool _initialRestart;
    private bool _startupTargetSaved;
    private bool _liveSeen;
    public int RestartTargetSavedEnds { get; private set; }

    private void RejectIdentity()
    {
        InvalidLines++;
        InvalidIdentityLines++;
    }
    private void ObserveIdentity(int userId, string? app, int team, bool bot, bool admission, IReadOnlyCollection<MatchPlayer> roster)
    {
        if (userId <= 0 || string.IsNullOrWhiteSpace(app) || team is not (2 or 3))
        {
            RejectIdentity();
            return;
        }

        var matches = roster.Where(x => x.UserId == app).ToArray();
        if (matches.Length != 1 || matches[0].IsBot != bot)
        {
            RejectIdentity();
            return;
        }

        if (admission) SideObservations.Add(new(userId, team, CompletedRounds));

        if (Players.TryGetValue(userId, out var previous))
        {
            if (previous.PlayerUserId != app || previous.IsBot != bot) RejectIdentity();
            else if (admission && !previous.AdmissionEvidence) Players[userId] = new(userId, app, team, bot, true);
            return;
        }

        Players[userId] = new(userId, app, team, bot, admission);
    }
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
                ObserveIdentity(userId, app, team, bot, false, roster);
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException or KeyNotFoundException)
            { RejectIdentity(); }
        }
    }
    public void Read(string text, Guid runId, int mapIndex, IReadOnlyCollection<MatchPlayer> roster)
    {
        foreach (var line in text.Split('\n'))
        {
            // Corroborate only the initial warmup termination inside this map's
            // explicit Restarting -> Live boundary. Other map logs are cumulative.
            if (_initialRestart && line.Contains("Team \"CT\" triggered \"Target_Saved\"", StringComparison.Ordinal))
                _startupTargetSaved = true;
            if (_initialRestart && line.Contains("World triggered \"Round_End\"", StringComparison.Ordinal))
            {
                if (_startupTargetSaved) RestartTargetSavedEnds++;
                _startupTargetSaved = false;
            }
            var identity = Identity.Match(line);
            if (identity.Success)
            {
                if (!Guid.TryParse(identity.Groups["run"].Value, out var run) || run != runId ||
                    !int.TryParse(identity.Groups["userid"].Value, out var userId) ||
                    !int.TryParse(identity.Groups["team"].Value, out var team) || team is not (2 or 3) ||
                    !int.TryParse(identity.Groups["bot"].Value, out var bot) || bot is not (0 or 1))
                { RejectIdentity(); continue; }

                ObserveIdentity(userId, identity.Groups["app"].Value, team, bot == 1, true, roster);
                continue;
            }

            if (line.Contains("CORLEON_ID ", StringComparison.Ordinal))
            {
                RejectIdentity();
                continue;
            }

            var round = Round.Match(line);
            if (round.Success)
            {
                if (!Guid.TryParse(round.Groups["run"].Value, out var run) || run != runId ||
                    !int.TryParse(round.Groups["map"].Value, out var index) ||
                    !int.TryParse(round.Groups["seq"].Value, out var sequence) ||
                    !int.TryParse(round.Groups["alpha"].Value, out var alpha) ||
                    !int.TryParse(round.Groups["bravo"].Value, out var bravo))
                { InvalidLines++; continue; }
                if (index != mapIndex) continue;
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
            if (phase.Success && Guid.TryParse(phase.Groups["run"].Value, out var phaseRun) &&
                int.TryParse(phase.Groups["map"].Value, out var phaseMap) &&
                int.TryParse(phase.Groups["alpha"].Value, out var phaseAlpha) &&
                int.TryParse(phase.Groups["bravo"].Value, out var phaseBravo))
            {
                _initialRestart = false;
                _startupTargetSaved = false;
                if (phaseRun != runId || phaseMap != mapIndex) continue;
                var name = phase.Groups["phase"].Value;
                _initialRestart = !_liveSeen && name == "Restarting" && phaseAlpha == 0 && phaseBravo == 0;
                if (name == "Live") _liveSeen = true;
                FinalStates.Add(new(name, phaseAlpha, phaseBravo));
            }
        }
    }
    public bool TryGetRoster(IReadOnlyCollection<MatchPlayer> roster, out Dictionary<int, MatchPlayer> resolved,
        IReadOnlySet<Guid>? verifiedAbsent = null)
    {
        resolved = [];
        if (InvalidIdentityLines != 0 || roster.Count == 0 || roster.Select(x => x.UserId).Distinct(StringComparer.Ordinal).Count() != roster.Count || roster.Select(x => x.Id).Distinct().Count() != roster.Count)
            return false;

        var byIdentity = roster.ToDictionary(x => x.UserId, StringComparer.Ordinal);
        var candidate = new Dictionary<int, MatchPlayer>();
        foreach (var session in Players.Values)
        {
            if (!session.AdmissionEvidence || !byIdentity.TryGetValue(session.PlayerUserId, out var player) || player.IsBot != session.IsBot) return false;
            candidate.Add(session.UserId, player);
        }
        var admitted = candidate.Values.Select(x => x.Id).ToHashSet();
        if (roster.Any(p => !admitted.Contains(p.Id) && verifiedAbsent?.Contains(p.Id) != true)) return false;
        resolved = candidate;
        return true;
    }
}
