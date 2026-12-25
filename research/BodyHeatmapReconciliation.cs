using System.Security.Cryptography;
using System.Text.Json;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;

// Offline replay of preserved artifacts only: no host, database, HTTP listener or game process.
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
var saved = JsonSerializer.Deserialize<TournamentResults>(File.ReadAllText(args[0]), json)!;
using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[1], "evidence-index.json")));
var output = new List<object>();
foreach (var map in saved.Maps)
{
    using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[1], map.Name, "manifest.json")));
    var run = manifest.RootElement.GetProperty("runId").GetGuid();
    var state = manifest.RootElement.GetProperty("state");
    var config = manifest.RootElement.GetProperty("detail").GetProperty("configuration");
    var teamIds = new Dictionary<string, Guid> { ["Alpha"] = Guid.NewGuid(), ["Bravo"] = Guid.NewGuid() };
    var roster = map.Players.Select(p => new MatchPlayer { Id = p.MatchPlayerId, UserId = p.UserId,
        DisplayName = p.Name, IsBot = p.IsBot, MapMatchId = map.MapMatchId!.Value, TournamentId = saved.TournamentId,
        TournamentParticipantId = Guid.NewGuid(), TournamentTeamId = teamIds[p.Team] }).ToArray();
    var server = new SourceServerEvidenceDecoder();
    var combat = new SourceServerCombatDecoder();
    foreach (var artifact in index.RootElement.EnumerateArray().Where(a => a.GetProperty("Map").GetString() == map.Name && a.GetProperty("Role").GetInt32() == 4))
    {
        var path = artifact.GetProperty("Path").GetString()!;
        var bytes = File.ReadAllBytes(path);
        Require(Convert.ToHexString(SHA256.HashData(bytes)).Equals(artifact.GetProperty("Sha256").GetString(), StringComparison.OrdinalIgnoreCase), "Artifact hash");
        var text = System.Text.Encoding.UTF8.GetString(bytes);
        server.Read(text, run, map.MapIndex, roster);
        combat.Read(text, run, map.MapIndex);
    }
    server.ReadRosterEvidence(manifest.RootElement.GetProperty("rosterEvidence").GetString()!, roster);
    Require(server.TryGetRoster(roster, out var sessions), "Frozen roster");
    Require(SourceTeamReconciliation.TryResolve(roster, sessions, server.SideObservations,
        config.GetProperty("switchAfter").GetInt32(), config.GetProperty("rounds").GetInt32(), out _, out var teams), "Team reconciliation");
    using var native = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[1], map.Name, "native.json")));
    Require(native.RootElement.GetProperty("captureIntegrity").GetString() == "Complete", "Native integrity");
    var decoder = new SourceEventDecoder();
    var rounds = new SourceRoundDecoder();
    foreach (var record in native.RootElement.GetProperty("records").EnumerateArray())
        if (decoder.Decode(record) is { } e) rounds.Observe(e);
    rounds.Complete();
    var scores = server.Rounds.OrderBy(r => r.Sequence).ToArray();
    Require(SourceOfficialRoundReconciliation.TryReconcile(rounds.Rounds, rounds.UnmatchedEnds, scores, server.FinalStates,
        config.GetProperty("rounds").GetInt32(), config.GetProperty("switchAfter").GetInt32(),
        state.GetProperty("alpha").GetInt32(), state.GetProperty("bravo").GetInt32(), rounds.LeadingEnds, server.RestartTargetSavedEnds), "Official rounds");
    var candidates = rounds.Rounds.Where(r => r.Status == "Completed").ToArray();
    Require(decoder.ErrorCount == 0 && server.InvalidLines == 0 && combat.UnparsedAttacks == 0 &&
        combat.UnparsedDeaths == 0 && combat.InvalidRoundMarkers == 0 && combat.Rounds.Count == scores.Length, "Complete parsing");
    Require(SourceKillReconciliation.Ordered(candidates, scores, combat, sessions, teams), "Ordered deaths");
    Require(SourceDamageReconciliation.TryReconcile(candidates, scores, combat, sessions, teams,
        candidates.SelectMany(r => r.CombatEvents).Any(e => e.Name == "player_hurt")), "Damage reconciliation");
    var official = candidates.Select(r => {
        var prior = map.Rounds.Single(p => p.Sequence == r.Sequence && p.Eligible);
        return new ExtractedRound(r.Sequence, r.Segment, r.StartTick, r.EndTick, true,
            prior.CounterTerroristTeam, prior.Winner, null, "{}");
    }).ToArray();
    var body = SourceBodyHitEvidence.Build(combat, scores, official, sessions, teams, true);
    Require(body.HitStatus == "Complete" && body.DamageStatus == "Complete", "Body coverage");
    foreach (var player in map.Players)
        Require(body.Hits.Where(h => h.AttackerMatchPlayerId == player.MatchPlayerId).Sum(h => h.EffectiveEnemyDamage) == player.EffectiveEnemyDamage, "Player damage totals");
    var replay = map with { Statistics = map.Statistics! with { BodyHits = body } };
    var scopes = new List<object>();
    void Scope(string? team = null, string? player = null, string? weapon = null) => scopes.Add(new {
        team, player, weapon, report = BodyHeatmapCalculator.Build([replay], map.TournamentMapId, team, player, weapon) });
    Scope();
    foreach (var team in new[] { "Alpha", "Bravo" }) Scope(team: team);
    foreach (var player in map.Players) Scope(player: player.UserId);
    foreach (var weapon in body.Hits.Select(h => h.Weapon).Distinct())
    {
        Scope(weapon: weapon);
        foreach (var player in map.Players) Scope(player: player.UserId, weapon: weapon);
    }
    output.Add(new { map = map.Name, rounds = official.Length, scopes });
}
File.WriteAllText(args[2], JsonSerializer.Serialize(output, json));
Console.WriteLine("Offline body replay passed: " + output.Count + " maps; source artifacts and revisions unchanged.");

static void Require(bool valid, string check)
{
    if (!valid) throw new InvalidDataException("Body replay failed: " + check);
}
