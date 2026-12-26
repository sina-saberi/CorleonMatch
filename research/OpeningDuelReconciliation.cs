using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;

// Original source replay only; no host, database, HTTP listener or game process.
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
var saved = JsonSerializer.Deserialize<TournamentResults>(File.ReadAllText(args[0]), json)!;
var reports = new List<object>();
foreach (var map in saved.Maps)
{
    var folder = Path.Combine(args[1], map.Name);
    using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "manifest.json")));
    var root = manifest.RootElement;
    var run = root.GetProperty("runId").GetGuid();
    var config = root.GetProperty("detail").GetProperty("configuration");
    var state = root.GetProperty("state");
    var teamIds = new Dictionary<string, Guid> { ["Alpha"] = Guid.NewGuid(), ["Bravo"] = Guid.NewGuid() };
    var players = map.Players.Select(p => new MatchPlayer { Id = p.MatchPlayerId, UserId = p.UserId,
        DisplayName = p.Name, IsBot = p.IsBot, MapMatchId = map.MapMatchId!.Value, TournamentId = saved.TournamentId,
        TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = teamIds[p.Team] }).ToArray();
    void Verify(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        Require(root.GetProperty("artifacts").EnumerateArray().Any(a => a.GetProperty("bytes").GetInt64() == bytes.Length &&
            a.GetProperty("sha256").GetString()!.Equals(hash, StringComparison.OrdinalIgnoreCase)), "Original artifact hash: " + path);
    }
    Verify(Path.Combine(folder, "match.dem"));
    var server = new SourceServerEvidenceDecoder();
    var combat = new SourceServerCombatDecoder();
    foreach (var path in Directory.GetFiles(folder, "native-*.log").Order())
    {
        Verify(path);
        var text = File.ReadAllText(path);
        server.Read(text, run, map.MapIndex, players);
        combat.Read(text, run, map.MapIndex);
    }
    server.ReadRosterEvidence(root.GetProperty("rosterEvidence").GetString()!, players);
    Require(server.TryGetRoster(players, out var sessions), "Roster");
    Require(SourceTeamReconciliation.TryResolve(players, sessions, server.SideObservations,
        config.GetProperty("switchAfter").GetInt32(), config.GetProperty("rounds").GetInt32(), out _, out var teams), "Teams");
    using var native = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "native.json")));
    Require(native.RootElement.GetProperty("captureIntegrity").GetString() == "Complete", "Native integrity");
    var decoder = new SourceEventDecoder(); var rounds = new SourceRoundDecoder();
    var entities = new SourceEntityStatisticsCollector(); var events = new List<SourceGameEvent>();
    foreach (var record in native.RootElement.GetProperty("records").EnumerateArray())
    {
        var e = decoder.Decode(record);
        entities.Observe(record, e);
        if (e is not null) { rounds.Observe(e); events.Add(e); }
    }
    rounds.Complete();
    var scores = server.Rounds.OrderBy(r => r.Sequence).ToArray();
    Require(SourceOfficialRoundReconciliation.TryReconcile(rounds.Rounds, rounds.UnmatchedEnds, scores, server.FinalStates,
        config.GetProperty("rounds").GetInt32(), config.GetProperty("switchAfter").GetInt32(),
        state.GetProperty("alpha").GetInt32(), state.GetProperty("bravo").GetInt32(), rounds.LeadingEnds, server.RestartTargetSavedEnds), "Official rounds");
    var completed = rounds.Rounds.Where(r => r.Status == "Completed").ToArray();
    Require(decoder.ErrorCount == 0 && server.InvalidLines == 0 && combat.UnparsedDeaths == 0 && combat.InvalidRoundMarkers == 0, "Parsing");
    Require(SourceKillReconciliation.Ordered(completed, scores, combat, sessions, teams), "Ordered enemy deaths");
    var official = completed.Select(r => {
        var prior = map.Rounds.Single(p => p.Sequence == r.Sequence && p.Eligible);
        return new ExtractedRound(r.Sequence, r.Segment, r.StartTick, r.EndTick, true, prior.CounterTerroristTeam, prior.Winner, null, "{}");
    }).ToArray();
    var activity = combat.FirearmEvidence.ReadPlayerActivity(players, sessions, teams, scores, official, combat.Rounds,
        true, server.RestartTargetSavedEnds > 0);
    Require(activity.DeathPositions is not null, "Paired exact spatial evidence");
    var totals = map.Players.Select(p => new ExtractedPlayerResult(p.MatchPlayerId, p.Rounds, p.Kills, p.Deaths,
        p.Assists, p.Headshots, p.EffectiveEnemyDamage, null, null, p.CoverageJson)).ToArray();
    var stats = SourceAdvancedStatistics.Build(players, sessions, teams, rounds.Rounds, official, scores, combat,
        totals, true, false, entities, events, activity: activity);
    Require(stats.OpeningDuels is not null && stats.OpeningDuels.All(e => e.KillerPosition is not null && e.VictimPosition is not null), "Opening pairs");
    var report = OpeningDuelReportCalculator.Build([map with { Statistics = stats }], new(saved.TournamentId));
    Require(report.EventStatus == "Complete" && report.PositionStatus == "Complete", "Report availability");
    var filtersChecked = 0;
    foreach (var role in new[] { "Killer", "Victim" })
    foreach (var team in new[] { "Alpha", "Bravo" })
    foreach (var side in new[] { "CT", "T" })
    foreach (var player in map.Players)
    {
        var filtered = OpeningDuelReportCalculator.Build([map with { Statistics = stats }], new(saved.TournamentId, map.TournamentMapId, team, player.UserId, side, role));
        var expected = report.Events.Count(e => { var p = role == "Killer" ? e.Killer : e.Victim; return p.Team == team && p.Side == side && p.UserId == player.UserId; });
        Require(filtered.MatchingEvents == expected, "Participant filters");
        filtersChecked++;
    }
    reports.Add(new { map = map.Name, run, officialRounds = official.Length, filtersChecked, report });
}
File.WriteAllText(args[2], JsonSerializer.Serialize(reports, json));
Console.WriteLine("Opening replay passed: " + reports.Count + " maps; originals and stored revisions unchanged.");
static void Require(bool valid, string message) { if (!valid) throw new InvalidDataException(message); }
