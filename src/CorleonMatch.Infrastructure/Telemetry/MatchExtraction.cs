using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Amazon.S3;
using CorleonMatch.Application.Agent.DemoUploads;
using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Domain.Tournaments.Enums;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Telemetry;

public sealed class MatchExtraction(IConfiguration config, NativeExtractorRunner runner, IDemoStorage storage) : IMatchExtraction
{
    private const string Bucket = "corleonmatch-demos";
    private const long MaxAnalysisResultBytes = 64L * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Explicit opt-in for trusted development captures only. This is not a sandbox.
    public bool Enabled
    {
        get
        {
            var isolated = config["Telemetry:ExtractorRuntime"]?.Equals("bubblewrap", StringComparison.OrdinalIgnoreCase) == true;
            if (isolated)
            {
                if (config["Telemetry:EnableIsolatedExtraction"] != "true" || !OperatingSystem.IsLinux() ||
                    !File.Exists("/usr/bin/bwrap") || !File.Exists("/usr/bin/prlimit")) return false;
            }
            else if (config["Telemetry:EnableTrustedDevelopmentExtraction"] != "true") return false;
            var path = config["Telemetry:ExtractorPath"] ?? "";
            var pin = config["Telemetry:ExtractorSha256"];
            if (pin is not { Length: 64 } || !pin.All(Uri.IsHexDigit)) return false;
            var runtime = config["Telemetry:ExtractorRuntime"] ?? "direct";
            if (runtime.Equals("wsl", StringComparison.OrdinalIgnoreCase))
            {
                var launcher = config["Telemetry:WslExecutable"] ??
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe");
                return OperatingSystem.IsWindows() && path.StartsWith("/", StringComparison.Ordinal) && File.Exists(launcher);
            }
            return (runtime.Equals("direct", StringComparison.OrdinalIgnoreCase) || isolated) &&
                Path.IsPathFullyQualified(path) && File.Exists(path);
        }
    }

    public async Task<ExtractionResult> ExtractAsync(MatchAnalysisRevision revision, MatchArtifact demo,
        MatchArtifact manifest, IReadOnlyList<MatchArtifact> logs, IReadOnlyList<MatchPlayer> players,
        string settingsJson, CancellationToken token)
    {
        if (!Enabled) throw new InvalidOperationException("Native extraction is disabled.");
        if (demo.Bytes is <= 0 or > DemoUploadHandler.MaxBytes || players.Count is < 2 or > 32)
            throw new InvalidDataException("Invalid demo or frozen roster.");
        var directory = CreatePrivateWorkspace();
        try
        {
            using var client = new AmazonS3Client(config["Minio:AccessKey"], config["Minio:SecretKey"],
                new AmazonS3Config { ServiceURL = config["Minio:Endpoint"], ForcePathStyle = true, AuthenticationRegion = "us-east-1" });

            var demoPath = Path.Combine(directory.FullName, "match.dem");
            await DownloadAsync(client, demo, demoPath, DemoUploadHandler.MaxBytes, token);
            var manifestPath = Path.Combine(directory.FullName, "manifest.json");
            await DownloadAsync(client, manifest, manifestPath, DemoUploadHandler.MaxManifestBytes, token);

            using var manifestDocument = JsonDocument.Parse(await File.ReadAllBytesAsync(manifestPath, token));
            var manifestRoot = manifestDocument.RootElement;
            if (manifestRoot.GetProperty("schemaVersion").GetInt32() != revision.SchemaVersion)
                throw new InvalidDataException("Manifest schema version does not match the analysis revision.");
            var runId = manifestRoot.GetProperty("runId").GetGuid();
            var state = manifestRoot.GetProperty("state");
            var mapIndex = state.GetProperty("mapIndex").GetInt32();
            var outcome = manifestRoot.GetProperty("outcome").GetString();
            var finalPhase = state.GetProperty("phase").GetString();
            var finalAlpha = state.GetProperty("alpha").GetInt32();
            var finalBravo = state.GetProperty("bravo").GetInt32();
            if (runId == Guid.Empty || mapIndex < 0 || outcome != "MapComplete" ||
                finalPhase != "MapComplete" || state.GetProperty("recording").GetBoolean())
                throw new InvalidDataException("Manifest does not describe a completed map capture.");

            var server = new SourceServerEvidenceDecoder();
            var combatLog = new SourceServerCombatDecoder();
            var logBytes = 0L;
            var deathmatchLogs = new System.Text.StringBuilder();
            foreach (var artifact in logs.OrderBy(x => x.Ordinal))
            {
                if (artifact.Bytes is <= 0 or > DemoUploadHandler.MaxLogBytes ||
                    (logBytes += artifact.Bytes) > DemoUploadHandler.MaxTotalLogBytes)
                    throw new InvalidDataException("Server logs exceed the validation budget.");
                var logName = artifact.Role == MatchArtifactRole.ConsoleLog ? "console.log" : $"game-{artifact.Ordinal}.log";
                var logPath = Path.Combine(directory.FullName, logName);
                await DownloadAsync(client, artifact, logPath, DemoUploadHandler.MaxLogBytes, token);
                if (artifact.Role == MatchArtifactRole.NativeLog)
                {
                    var logText = await File.ReadAllTextAsync(logPath, token);
                    deathmatchLogs.AppendLine(logText);
                    server.Read(logText, runId, mapIndex, players);
                    combatLog.Read(logText, runId, mapIndex);
                }
            }
            if (manifestRoot.TryGetProperty("rosterEvidence", out var rosterEvidence) &&
                rosterEvidence.ValueKind == JsonValueKind.String)
                server.ReadRosterEvidence(rosterEvidence.GetString() ?? "", players);

            var exit = await runner.ExtractAsync(directory.FullName, token);
            if (exit is not (0 or 1)) throw new InvalidDataException("Extractor rejected demo.");
            var nativePath = Path.Combine(directory.FullName, "native.json");
            var nativeInfo = new FileInfo(nativePath);
            if (!nativeInfo.Exists || nativeInfo.Length is <= 0 or > NativeExtractorRunner.OutputLimit)
                throw new InvalidDataException("Extraction result exceeds validation budget.");

            await using var nativeStream = File.OpenRead(nativePath);
            using var document = await JsonDocument.ParseAsync(nativeStream, cancellationToken: token);
            var root = document.RootElement;
            var records = root.GetProperty("records");
            if (root.GetProperty("schemaVersion").GetInt32() != revision.SchemaVersion ||
                root.GetProperty("extractorVersion").GetString() != revision.ExtractorVersion ||
                records.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Extraction contract mismatch.");
            var header = records.EnumerateArray().FirstOrDefault(x =>
                x.TryGetProperty("kind", out var kind) && kind.GetString() == "header");
            if (header.ValueKind != JsonValueKind.Object ||
                header.GetProperty("map").GetString() != state.GetProperty("map").GetString() ||
                header.GetProperty("ticks").GetInt32() <= 0 ||
                header.GetProperty("duration").GetDouble() <= 0)
                throw new InvalidDataException("Demo header does not match the completed map.");
            var nativeDiagnostics = root.GetProperty("diagnostics");
            var integrity = root.GetProperty("captureIntegrity").GetString();
            var stopSeen = nativeDiagnostics.GetProperty("stopSeen").GetBoolean();
            var parserError = nativeDiagnostics.GetProperty("parserError");
            var propertyErrors = nativeDiagnostics.GetProperty("propertyErrors").GetInt32();
            if (integrity is not ("Complete" or "Partial") ||
                (integrity == "Complete") != (exit == 0) ||
                (integrity == "Complete" && (!stopSeen || parserError.ValueKind != JsonValueKind.Null || propertyErrors != 0)))
                throw new InvalidDataException("Extractor integrity diagnostics are inconsistent.");

            var decoder = new SourceEventDecoder();
            var roundDecoder = new SourceRoundDecoder();
            var entityStatistics = new SourceEntityStatisticsCollector();
            var gameEvents = new List<SourceGameEvent>();
            foreach (var record in records.EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                var gameEvent = decoder.Decode(record);
                entityStatistics.Observe(record, gameEvent);
                if (gameEvent is not null) { gameEvents.Add(gameEvent); roundDecoder.Observe(gameEvent); }
            }
            roundDecoder.Complete();

            using var settings = JsonDocument.Parse(settingsJson);
            if (settings.RootElement.TryGetProperty("kind", out var sessionKind) && sessionKind.GetString() == "Deathmatch")
            {
                var freeForAll = settings.RootElement.GetProperty("freeForAll").GetBoolean();
                var individual = SourceDeathmatchAnalysis.Build(runId, mapIndex, players, deathmatchLogs.ToString(),
                    gameEvents, freeForAll, integrity == "Complete" && decoder.ErrorCount == 0);
                DeathmatchAnalysisPolicy.Validate(individual, players);
                var bytes = JsonSerializer.SerializeToUtf8Bytes(individual, Json);
                if (bytes.LongLength > MaxAnalysisResultBytes) throw new InvalidDataException("Deathmatch report exceeds size limit.");
                var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                var objectKey = $"analysis/{revision.Id:N}/{hash}.json";
                await using var stream = new MemoryStream(bytes, false);
                await storage.StoreAsync(objectKey, stream, bytes.Length, hash, token);
                if (!await storage.VerifyAsync(objectKey, bytes.Length, hash, token))
                    throw new IOException("Deathmatch analysis object could not be verified.");
                return individual with { ObjectKey = objectKey };
            }
            var configRounds = settings.RootElement.GetProperty("rounds").GetInt32();
            var switchAfter = settings.RootElement.GetProperty("switchAfter").GetInt32();
            if (configRounds is < 1 or > 64 || switchAfter < 1 || switchAfter >= configRounds)
                throw new InvalidDataException("Frozen match settings are invalid.");

            var candidates = roundDecoder.Rounds.Where(x => x.Status == "Completed").ToArray();
            var authoritative = server.Rounds.OrderBy(x => x.Sequence).ToArray();
            var startupRestart = server.RestartTargetSavedEnds > 0 || roundDecoder.Rounds.TakeWhile(r => r.Status != "Completed").Any(r => r.Status == "Restart");
            var participation = combatLog.FirearmEvidence.ReadParticipation(players, authoritative, startupRestart);
            var absent = participation is null ? null : players.Where(p => participation.All(round => !round.Played.Contains(p.Id))).Select(p => p.Id).ToHashSet();
            var identityConsistent = server.TryGetRoster(players, out var userIds, absent);
            var initialSessions = identityConsistent
                ? server.Players.Values.GroupBy(x => x.PlayerUserId).Select(x => x.First()).ToArray()
                : Array.Empty<SourceServerEvidenceDecoder.PlayerSession>();
            var teamMapValid = SourceTeamReconciliation.TryResolve(players, userIds, server.SideObservations,
                switchAfter, configRounds, out var alphaTeamId, out var teamByPlayer, absent);

            var liveSeen = server.FinalStates.Any(x => x.Phase == "Live");
            var finalSeen = server.FinalStates.LastOrDefault(x => x.Phase == "MapComplete");
            var serverLogsComplete = logs.Any(x => x.Role == MatchArtifactRole.ConsoleLog) && logs.Any(x => x.Role == MatchArtifactRole.NativeLog);
            var combatLogsComplete = authoritative.Length > 0 && combatLog.InvalidRoundMarkers == 0 && combatLog.UnparsedAttacks == 0 && combatLog.UnparsedDeaths == 0 &&
                combatLog.Rounds.Count == authoritative.Length && authoritative.All(x => combatLog.Rounds.ContainsKey(x.Sequence));
            var reconciled = integrity == "Complete" && serverLogsComplete && decoder.ErrorCount == 0 && server.InvalidLines == 0 &&
                identityConsistent && teamMapValid && liveSeen && finalSeen is not null &&
                (!combatLog.FirearmEvidence.HasParticipation || participation is not null) &&
                SourceOfficialRoundReconciliation.TryReconcile(roundDecoder.Rounds, roundDecoder.UnmatchedEnds,
                    server.Rounds, server.FinalStates, configRounds, switchAfter, finalAlpha, finalBravo,
                    roundDecoder.LeadingEnds, server.RestartTargetSavedEnds);

            var extractedRounds = new List<ExtractedRound>();
            var officialIndex = 0;
            foreach (var candidate in roundDecoder.Rounds)
            {
                var eligible = false;
                string? ctTeam = null;
                string? winnerTeam = null;
                string? reason = candidate.Reason is null ? candidate.Status : $"reason:{candidate.Reason}";
                object provenance;
                if (candidate.Status == "Completed")
                {
                    if (teamMapValid)
                    {
                        var ct = officialIndex < switchAfter ? TeamSide.Alpha : TeamSide.Bravo;
                        ctTeam = ct.ToString();
                        if (candidate.Winner is 2 or 3)
                            winnerTeam = (candidate.Winner == 3 ? ct : ct == TeamSide.Alpha ? TeamSide.Bravo : TeamSide.Alpha).ToString();
                    }
                    eligible = reconciled;
                    var serverRound = officialIndex < authoritative.Length ? authoritative[officialIndex] : null;
                    provenance = new
                    {
                        source = "SourceTV+SourceMod",
                        candidate.StartTick,
                        demoWinner = candidate.Winner,
                        serverSequence = serverRound?.Sequence,
                        scoreAlpha = serverRound?.Alpha,
                        scoreBravo = serverRound?.Bravo,
                        reconciled = eligible
                    };
                    officialIndex++;
                }
                else provenance = new { source = "SourceTV", candidate.StartTick, status = candidate.Status, reconciled = false };
                extractedRounds.Add(new(candidate.Sequence, candidate.Segment, candidate.StartTick, candidate.EndTick,
                    eligible, ctTeam, winnerTeam, reason, JsonSerializer.Serialize(provenance, Json)));
            }

            var killEventsReconciled = reconciled && combatLogsComplete &&
                decoder.AvailableEvents.Contains("player_death") &&
                ReconcileKills(roundDecoder.Rounds.Where(x => x.Status == "Completed").ToArray(),
                    authoritative, combatLog, userIds, teamByPlayer);
            var attendanceMatchesCombat = participation is null || (candidates.Length == participation.Count &&
                candidates.Select((round, index) => round.CombatEvents.Where(e => e.Name is "player_death" or "player_hurt").All(e =>
                    userIds.TryGetValue((int)e.Fields["userid"], out var victim) && participation[index].Played.Contains(victim.Id) &&
                    (!userIds.TryGetValue((int)e.Fields["attacker"], out var attacker) || participation[index].Played.Contains(attacker.Id)))).All(valid => valid));
            var combatStatsReconciled = reconciled && killEventsReconciled && attendanceMatchesCombat;
            var demoHasDamageEvents = candidates.SelectMany(x => x.CombatEvents).Any(x => x.Name == "player_hurt");
            var damageEventsReconciled = combatStatsReconciled && decoder.ErrorCount == 0 &&
                SourceDamageReconciliation.TryReconcile(candidates, authoritative, combatLog, userIds, teamByPlayer, demoHasDamageEvents);
            var eligibleRounds = extractedRounds.Where(r => r.Eligible).ToArray();
            var verifiedParticipation = combatStatsReconciled ? participation : null;
            var tickInterval = header.GetProperty("duration").GetDouble() / header.GetProperty("ticks").GetInt32();
            var accuracy = combatLog.FirearmEvidence.Calculate(players, userIds, teamByPlayer, authoritative,
                eligibleRounds, combatLog.Rounds, combatStatsReconciled && combatLogsComplete, startupRestart, tickInterval, verifiedParticipation);
            var activity = combatLog.FirearmEvidence.ReadPlayerActivity(players, userIds, teamByPlayer, authoritative,
                eligibleRounds, combatLog.Rounds, reconciled && combatLogsComplete &&
                (!combatLog.FirearmEvidence.HasParticipation || verifiedParticipation is not null), startupRestart, verifiedParticipation);
            var extractedPlayers = BuildPlayerResults(players, userIds, roundDecoder.Rounds, decoder,
                combatLog, combatLogsComplete, reconciled, combatStatsReconciled, damageEventsReconciled, teamByPlayer, extractedRounds, accuracy, verifiedParticipation);
            var statistics = SourceAdvancedStatistics.Build(players, userIds, teamByPlayer, roundDecoder.Rounds,
                extractedRounds, authoritative, combatLog, extractedPlayers, combatStatsReconciled,
                damageEventsReconciled, entityStatistics, gameEvents,
                tickInterval,
                activity, verifiedParticipation, combatLog.FirearmEvidence.ReadClutches(players, userIds, teamByPlayer,
                    authoritative, eligibleRounds, candidates, combatLog, combatStatsReconciled, verifiedParticipation)) with { AccuracyStatus = accuracy.Status };
            statistics = statistics with { Players = statistics.Players.Select(p => p with
                { WeaponAccuracy = accuracy.Weapons?.GetValueOrDefault(p.MatchPlayerId) }).ToArray(),
                BodyHits = SourceBodyHitEvidence.Build(combatLog, authoritative, extractedRounds,
                    userIds, teamByPlayer, damageEventsReconciled) };
            var diagnostics = JsonSerializer.Serialize(new
            {
                runId,
                mapIndex,
                captureIntegrity = integrity,
                native = nativeDiagnostics,
                decodedEvents = decoder.DecodedCount,
                decodingErrors = decoder.ErrorCount,
                invalidServerEvidenceLines = server.InvalidLines,
                unmatchedRoundEnds = roundDecoder.UnmatchedEnds,
                leadingRoundEnds = roundDecoder.LeadingEnds,
                serverRestartTargetSavedEnds = server.RestartTargetSavedEnds,
                mappedPlayers = server.Players.Count,
                admissionIdentityCoverage = initialSessions.Count(x => x.AdmissionEvidence),
                rosterComplete = identityConsistent,
                teamMappingValid = teamMapValid,
                serverLogsComplete,
                combatLogsComplete,
                unparsedAttacks = combatLog.UnparsedAttacks,
                unparsedDeaths = combatLog.UnparsedDeaths,
                invalidCombatRoundMarkers = combatLog.InvalidRoundMarkers,
                serverCombatKills = combatLog.Rounds.Values.Sum(x => x.Kills.Count),
                authoritativeRounds = authoritative.Length,
                reconstructedRounds = candidates.Length,
                roundsReconciled = reconciled,
                killEventsReconciled,
                combatStatsReconciled,
                participationVerified = verifiedParticipation is not null,
                damageEventsReconciled,
                damageEvidenceSource = damageEventsReconciled ? (demoHasDamageEvents ? "ServerLog+SourceTV" : "ServerLog" ) : "Unavailable",
                worldDamageEvents = combatLog.Rounds.Values.Sum(r => r.Events.OfType<SourceServerCombatDecoder.WorldDamageEvent>().Count()),
                assistCoverageComplete = combatLog.AssistCoverageComplete,
                orderedCombatComplete = statistics.OrderedCombatComplete,
                firearmAccuracy = accuracy.Status,
                demoKills = roundDecoder.Rounds.SelectMany(x => x.CombatEvents).Count(x => x.Name == "player_death"),
                finalScore = new { finalAlpha, finalBravo },
                stats = new
                {
                    players = extractedPlayers.Count,
                    demoKills = extractedPlayers.Sum(x => x.Kills ?? 0),
                    deaths = extractedPlayers.Sum(x => x.Deaths ?? 0),
                    enemyDamage = extractedPlayers.Sum(x => x.EffectiveEnemyDamage ?? 0),
                    assists = extractedPlayers.Sum(x => x.Assists ?? 0)
                },
                coverage = new
                {
                    assists = damageEventsReconciled && combatLog.AssistCoverageComplete ? $"Server damage ledger at {combatLog.AssistThreshold} HP threshold" : "Unavailable: complete server combat logs required",
                    damage = damageEventsReconciled ? "Server log health-delta reconstruction" : "Unavailable: complete server combat logs required",
                    shots = accuracy.Status is "Complete" or "NoShots" ? "Reconciled official firearm events and matching native damage" : accuracy.Status,
                    publication = "Draft"
                }
            }, Json);

            var outputPath = Path.Combine(directory.FullName, "analysis.json");
            var output = JsonSerializer.SerializeToUtf8Bytes(new
            {
                schemaVersion = 1,
                revisionId = revision.Id,
                diagnostics,
                rounds = extractedRounds,
                statistics,
                playerResults = extractedPlayers
            }, Json);
            if ((long)output.Length is <= 0 or > MaxAnalysisResultBytes)
                throw new InvalidDataException("Analysis result exceeds the publication size limit.");
            await File.WriteAllBytesAsync(outputPath, output, token);
            await using var result = File.OpenRead(outputPath);
            var sha = Convert.ToHexString(await SHA256.HashDataAsync(result, token)).ToLowerInvariant();
            result.Position = 0;
            var key = $"analysis/{revision.Id:N}/{sha}.json";
            // StoreAsync returns false for a newly created object and true for an identical existing object.
            // Both are successful writes; verification is the authoritative publication check.
            await storage.StoreAsync(key, result, result.Length, sha, token);
            if (!await storage.VerifyAsync(key, result.Length, sha, token))
                throw new IOException("Analysis result could not be verified in object storage.");
            return new ExtractionResult(key, diagnostics, extractedRounds, extractedPlayers, statistics);
        }
        finally { await DeleteWorkspaceAsync(directory); }
    }

    private static bool ReconcileRounds(IReadOnlyList<SourceRound> demoRounds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> serverRounds, int switchAfter,
        Guid alphaTeamId, int finalAlpha, int finalBravo)
    {
        var alpha = 0;
        var bravo = 0;
        var previousSequence = 0;
        for (var i = 0; i < demoRounds.Count; i++)
        {
            var demo = demoRounds[i];
            var server = serverRounds[i];
            if (server.Sequence <= previousSequence || server.Alpha + server.Bravo != i + 1 ||
                server.Alpha < alpha || server.Bravo < bravo ||
                server.Alpha - alpha + server.Bravo - bravo != 1)
                return false;
            var ct = i < switchAfter ? TeamSide.Alpha : TeamSide.Bravo;
            var winner = demo.Winner == 3 ? ct :
                demo.Winner == 2 ? (ct == TeamSide.Alpha ? TeamSide.Bravo : TeamSide.Alpha) : (TeamSide?)null;
            if (winner is null) return false;
            if (winner == TeamSide.Alpha) alpha++; else bravo++;
            if (server.Alpha != alpha || server.Bravo != bravo) return false;
            previousSequence = server.Sequence;
        }
        return alpha == finalAlpha && bravo == finalBravo && alphaTeamId != Guid.Empty;
    }

    private static bool ReconcileKills(IReadOnlyList<SourceRound> demoRounds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> authoritative,
        SourceServerCombatDecoder combatLog, IReadOnlyDictionary<int, MatchPlayer> userIds,
        IReadOnlyDictionary<Guid, TeamSide> teamByPlayer)
    {
        return SourceKillReconciliation.TryReconcile(demoRounds, authoritative, combatLog, userIds, teamByPlayer);
    }

    private static IReadOnlyList<ExtractedPlayerResult> BuildPlayerResults(
        IReadOnlyList<MatchPlayer> players, IReadOnlyDictionary<int, MatchPlayer> userIds,
        IReadOnlyList<SourceRound> rounds, SourceEventDecoder decoder, SourceServerCombatDecoder combatLog,
        bool combatLogsComplete, bool roundsReconciled, bool combatStatsReconciled, bool damageEventsReconciled,
        IReadOnlyDictionary<Guid, TeamSide> teamByPlayer, IReadOnlyList<ExtractedRound> official, SourceFirearmEvidence.Result accuracy,
        IReadOnlyList<SourceFirearmEvidence.RoundParticipation>? participation)
    {
        var deaths = players.ToDictionary(x => x.Id, _ => 0);
        var kills = players.ToDictionary(x => x.Id, _ => 0);
        var headshots = players.ToDictionary(x => x.Id, _ => 0);
        var teamKills = 0;
        var sessionAliases = userIds.GroupBy(x => x.Value.Id)
            .SelectMany(g => g.Select(session => (session.Key, Canonical: g.Min(s => s.Key))))
            .ToDictionary(s => s.Key, s => s.Canonical);
        var assistsByUserId = combatLog.CalculateAssists(sessionAliases);
        var (damageByUserId, unknownDamageUsers) = combatLog.CalculateEnemyDamage();
        foreach (var gameEvent in rounds.Where(x => x.Status == "Completed").SelectMany(x => x.CombatEvents))
        {
            if (gameEvent.Name != "player_death") continue;
            int Get(string name) => gameEvent.Fields.TryGetValue(name, out var value) && value is int n ? n : 0;
            var victimId = Get("userid");
            var attackerId = Get("attacker");
            if (userIds.TryGetValue(victimId, out var victim)) deaths[victim.Id]++;
            if (attackerId <= 0 || attackerId == victimId ||
                !userIds.TryGetValue(attackerId, out var attacker) ||
                !userIds.TryGetValue(victimId, out victim)) continue;
            if (!teamByPlayer.TryGetValue(attacker.Id, out var attackerTeam) ||
                !teamByPlayer.TryGetValue(victim.Id, out var victimTeam)) continue;
            if (attackerTeam == victimTeam) teamKills++;
            else
            {
                kills[attacker.Id]++;
                if (gameEvent.Fields.TryGetValue("headshot", out var hs) && hs is true) headshots[attacker.Id]++;
            }
        }

        var sessionsByPlayer = userIds.GroupBy(x => x.Value.Id)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Key).ToArray());
        return players.Select(player =>
        {
            var known = sessionsByPlayer.TryGetValue(player.Id, out var sessions);
            var playerRounds = participation?.Count(round => round.Played.Contains(player.Id));
            var validCombat = combatStatsReconciled && (known || playerRounds == 0) && decoder.ErrorCount == 0;
            var validLogStats = validCombat && combatLogsComplete && damageEventsReconciled;
            var sessionIds = sessions ?? [];
            var unknownDamage = sessionIds.Any(unknownDamageUsers.Contains);
            var assists = sessionIds.Sum(id => assistsByUserId.GetValueOrDefault(id));
            var enemyDamage = sessionIds.Sum(id => damageByUserId.GetValueOrDefault(id));
            var (shots, hits) = accuracy.Players.GetValueOrDefault(player.Id);
            var coverage = JsonSerializer.Serialize(new
            {
                policyVersion = ExtractedAnalysisPolicy.CurrentVersion,
                identityResolved = known,
                kills = validCombat ? "Demo deaths matched to server deaths; enemy kills only" : "Unavailable: death evidence not reconciled",
                deaths = validCombat ? "All reconciled deaths including friendly, suicide and world" : "Unavailable: death evidence not reconciled",
                headshots = validCombat ? "Enemy kills with matching demo/server headshot flag; denominator is enemy kills" : "Unavailable: headshot evidence not reconciled",
                roundsReconciled,
                combatStatsReconciled,
                damageEventsReconciled,
                damageEvidenceSource = damageEventsReconciled ? (rounds.Where(x => x.Status == "Completed").SelectMany(x => x.CombatEvents).Any(x => x.Name == "player_hurt") ? "ServerLog+SourceTV" : "ServerLog" ) : "Unavailable",
                combatLogsComplete,
                teamKillsExcluded = teamKills,
                assistThreshold = combatLog.AssistThreshold,
                assistCoverageComplete = combatLog.AssistCoverageComplete,
                assists = validLogStats && combatLog.AssistCoverageComplete ? "Server log damage ledger; all qualifying contributors" : "Unavailable: complete server combat log required",
                damage = validLogStats && !unknownDamage ? "Effective enemy HP damage from server log health deltas" : "Unavailable: one or more damage observations were incomplete",
                shots = shots is not null ? "Reconciled official firearm events and matching native damage" : accuracy.Status
            }, Json);
            return new ExtractedPlayerResult(player.Id,
                validCombat ? playerRounds ?? rounds.Count(x => x.Status == "Completed") : null,
                validCombat ? kills[player.Id] : null, validCombat ? deaths[player.Id] : null,
                validLogStats && combatLog.AssistCoverageComplete ? assists : null, validCombat ? headshots[player.Id] : null,
                validLogStats && !unknownDamage ? enemyDamage : null, shots, hits, coverage, validCombat ? SourceCombatBreakdown.Build(player.Id, rounds, official, userIds, teamByPlayer, participation) : null);
        }).ToArray();
    }

    private static DirectoryInfo CreatePrivateWorkspace()
    {
        var directory = Directory.CreateTempSubdirectory("corleon-analysis-");
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var user = WindowsIdentity.GetCurrent().User
                    ?? throw new InvalidOperationException("Unable to resolve the analysis workspace owner.");
                var security = new DirectorySecurity();
                security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
                security.SetOwner(user);
                security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow));
                security.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Allow));
                directory.SetAccessControl(security);
            }
            else
            {
                File.SetUnixFileMode(directory.FullName,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            return directory;
        }
        catch
        {
            directory.Delete(recursive: true);
            throw;
        }
    }

    private static async Task DeleteWorkspaceAsync(DirectoryInfo directory)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (directory.Exists) directory.Delete(recursive: true);
                return;
            }
            catch (IOException) when (attempt < 9)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100));
            }
            catch (UnauthorizedAccessException) when (attempt < 9)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100));
            }
        }

        if (directory.Exists) directory.Delete(recursive: true);
    }

    private static async Task DownloadAsync(IAmazonS3 client, MatchArtifact artifact, string path,
        long maxBytes, CancellationToken token)
    {
        if (artifact.Bytes is <= 0 || artifact.Bytes > maxBytes)
            throw new InvalidDataException("Stored artifact exceeds its size limit.");
        using var response = await client.GetObjectAsync(Bucket, artifact.ObjectKey, token);
        if (response.ContentLength != artifact.Bytes)
            throw new InvalidDataException("Stored artifact length differs from its manifest.");
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[65536];
        long length = 0;
        int count;
        while ((count = await response.ResponseStream.ReadAsync(buffer, token)) != 0)
        {
            length += count;
            if (length > artifact.Bytes || length > maxBytes)
                throw new InvalidDataException("Stored artifact exceeds its declared length.");
            hash.AppendData(buffer, 0, count);
            await output.WriteAsync(buffer.AsMemory(0, count), token);
        }
        if (length != artifact.Bytes ||
            !Convert.ToHexString(hash.GetHashAndReset()).Equals(artifact.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Stored artifact SHA-256 verification failed.");
    }
}
