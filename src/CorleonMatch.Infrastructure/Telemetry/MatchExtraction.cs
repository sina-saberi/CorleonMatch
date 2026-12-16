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
            if (config["Telemetry:EnableTrustedDevelopmentExtraction"] != "true") return false;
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
            return runtime.Equals("direct", StringComparison.OrdinalIgnoreCase) &&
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
            if (!nativeInfo.Exists || nativeInfo.Length is <= 0 or > 64L * 1024 * 1024)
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
            foreach (var record in records.EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                var gameEvent = decoder.Decode(record);
                if (gameEvent is not null) roundDecoder.Observe(gameEvent);
            }
            roundDecoder.Complete();

            using var settings = JsonDocument.Parse(settingsJson);
            var configRounds = settings.RootElement.GetProperty("rounds").GetInt32();
            var switchAfter = settings.RootElement.GetProperty("switchAfter").GetInt32();
            if (configRounds is < 1 or > 64 || switchAfter < 1 || switchAfter >= configRounds)
                throw new InvalidDataException("Frozen match settings are invalid.");

            var mapped = server.TryGetRoster(players, out var userIds);
            var identityConsistent = mapped && server.Players.Values.All(session =>
            {
                var player = players.Single(x => x.UserId == session.PlayerUserId);
                return player.IsBot == session.IsBot;
            });
            var initialSessions = server.Players.Values.GroupBy(x => x.PlayerUserId).Select(x => x.First()).ToArray();
            var teamMapping = initialSessions.SelectMany(session =>
            {
                var player = players.SingleOrDefault(x => x.UserId == session.PlayerUserId);
                return player is null ? Array.Empty<(Guid TournamentTeamId, int InitialGameTeam)>() :
                    new[] { (player.TournamentTeamId, session.InitialGameTeam) };
            }).ToArray();
            var teamMapValid = initialSessions.Length == players.Count && initialSessions.All(x => x.AdmissionEvidence) && teamMapping.Length == players.Count &&
                teamMapping.GroupBy(x => x.TournamentTeamId).Count() == 2 &&
                teamMapping.GroupBy(x => x.TournamentTeamId).All(g => g.Select(x => x.InitialGameTeam).Distinct().Count() == 1) &&
                teamMapping.Select(x => x.InitialGameTeam).Distinct().Count() == 2 &&
                teamMapping.All(x => x.InitialGameTeam is 2 or 3);
            var alphaTeamId = teamMapValid ? teamMapping.Single(x => x.InitialGameTeam == 3).TournamentTeamId : Guid.Empty;
            var bravoTeamId = teamMapValid ? teamMapping.Single(x => x.InitialGameTeam == 2).TournamentTeamId : Guid.Empty;
            var teamByPlayer = players.ToDictionary(x => x.Id,
                x => x.TournamentTeamId == alphaTeamId ? TeamSide.Alpha : TeamSide.Bravo);

            var candidates = roundDecoder.Rounds.Where(x => x.Status == "Completed").ToArray();
            var authoritative = server.Rounds.OrderBy(x => x.Sequence).ToArray();
            var liveSeen = server.FinalStates.Any(x => x.Phase == "Live");
            var finalSeen = server.FinalStates.LastOrDefault(x => x.Phase == "MapComplete");
            var serverLogsComplete = logs.Any(x => x.Role == MatchArtifactRole.ConsoleLog) && logs.Any(x => x.Role == MatchArtifactRole.NativeLog);
            var combatLogsComplete = authoritative.Length > 0 && combatLog.InvalidRoundMarkers == 0 && combatLog.UnparsedAttacks == 0 &&
                combatLog.Rounds.Count == authoritative.Length && authoritative.All(x => combatLog.Rounds.ContainsKey(x.Sequence));
            var reconciled = integrity == "Complete" && serverLogsComplete && decoder.ErrorCount == 0 && server.InvalidLines == 0 &&
                identityConsistent && teamMapValid && liveSeen && finalSeen is not null &&
                roundDecoder.UnmatchedEnds == 0 && roundDecoder.Rounds.All(x => x.Status is "Completed" or "Restart") &&
                candidates.Length == configRounds && authoritative.Length == configRounds &&
                finalSeen.Alpha == finalAlpha && finalSeen.Bravo == finalBravo &&
                ReconcileRounds(candidates, authoritative, switchAfter, alphaTeamId, finalAlpha, finalBravo);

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
                ReconcileKills(roundDecoder.Rounds.Where(x => x.Status == "Completed").ToArray(),
                    authoritative, combatLog, userIds, teamByPlayer);
            var combatStatsReconciled = reconciled && killEventsReconciled;
            var extractedPlayers = BuildPlayerResults(players, userIds, roundDecoder.Rounds, decoder,
                combatLog, combatLogsComplete, reconciled, combatStatsReconciled, teamByPlayer);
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
                mappedPlayers = server.Players.Count,
                admissionIdentityCoverage = initialSessions.Count(x => x.AdmissionEvidence),
                rosterComplete = identityConsistent,
                teamMappingValid = teamMapValid,
                serverLogsComplete,
                combatLogsComplete,
                unparsedAttacks = combatLog.UnparsedAttacks,
                invalidCombatRoundMarkers = combatLog.InvalidRoundMarkers,
                serverCombatKills = combatLog.Rounds.Values.Sum(x => x.Kills.Count),
                authoritativeRounds = authoritative.Length,
                reconstructedRounds = candidates.Length,
                roundsReconciled = reconciled,
                killEventsReconciled,
                combatStatsReconciled,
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
                    assists = combatLogsComplete ? $"Server damage ledger at {combatLog.AssistThreshold} HP threshold" : "Unavailable: complete server combat logs required",
                    damage = combatLogsComplete ? "Server log health-delta reconstruction" : "Unavailable: complete server combat logs required",
                    shots = "No stable shot identifier in captured event schema",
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
            return new ExtractionResult(key, diagnostics, extractedRounds, extractedPlayers);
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
        if (demoRounds.Count != authoritative.Count) return false;
        static string Key(int attacker, int victim, string weapon) =>
            $"{attacker}:{victim}:{weapon.Trim().ToLowerInvariant()}";

        for (var i = 0; i < demoRounds.Count; i++)
        {
            if (!combatLog.Rounds.TryGetValue(authoritative[i].Sequence, out var serverRound)) return false;
            var demoKills = new List<string>();
            foreach (var gameEvent in demoRounds[i].CombatEvents.Where(x => x.Name == "player_death"))
            {
                if (!gameEvent.Fields.TryGetValue("attacker", out var attackerValue) || attackerValue is not int attackerId ||
                    !gameEvent.Fields.TryGetValue("userid", out var victimValue) || victimValue is not int victimId ||
                    attackerId <= 0 || attackerId == victimId) continue;
                if (!userIds.TryGetValue(attackerId, out var attacker) ||
                    !userIds.TryGetValue(victimId, out var victim) ||
                    !gameEvent.Fields.TryGetValue("weapon", out var weaponValue) || weaponValue is not string weapon)
                    return false;
                if (teamByPlayer[attacker.Id] != teamByPlayer[victim.Id])
                    demoKills.Add(Key(attackerId, victimId, weapon));
            }

            var serverKills = new List<string>();
            foreach (var kill in serverRound.Kills)
            {
                if (kill.AttackerUserId <= 0 || kill.AttackerUserId == kill.VictimUserId ||
                    kill.AttackerTeam is not ("CT" or "TERRORIST") ||
                    kill.VictimTeam is not ("CT" or "TERRORIST") ||
                    kill.AttackerTeam == kill.VictimTeam) continue;
                if (!userIds.ContainsKey(kill.AttackerUserId) || !userIds.ContainsKey(kill.VictimUserId))
                    return false;
                serverKills.Add(Key(kill.AttackerUserId, kill.VictimUserId, kill.Weapon));
            }
            if (!demoKills.OrderBy(x => x, StringComparer.Ordinal)
                    .SequenceEqual(serverKills.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal))
                return false;
        }
        return true;
    }

    private static IReadOnlyList<ExtractedPlayerResult> BuildPlayerResults(
        IReadOnlyList<MatchPlayer> players, IReadOnlyDictionary<int, MatchPlayer> userIds,
        IReadOnlyList<SourceRound> rounds, SourceEventDecoder decoder, SourceServerCombatDecoder combatLog,
        bool combatLogsComplete, bool roundsReconciled, bool combatStatsReconciled,
        IReadOnlyDictionary<Guid, TeamSide> teamByPlayer)
    {
        var deaths = players.ToDictionary(x => x.Id, _ => 0);
        var kills = players.ToDictionary(x => x.Id, _ => 0);
        var headshots = players.ToDictionary(x => x.Id, _ => 0);
        var teamKills = 0;
        var assistsByUserId = combatLog.CalculateAssists();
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
            if (teamByPlayer[attacker.Id] == teamByPlayer[victim.Id]) teamKills++;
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
            var validCombat = combatStatsReconciled && known && decoder.ErrorCount == 0;
            var validLogStats = validCombat && combatLogsComplete;
            var sessionIds = sessions ?? [];
            var unknownDamage = sessionIds.Any(unknownDamageUsers.Contains);
            var assists = sessionIds.Sum(id => assistsByUserId.GetValueOrDefault(id));
            var enemyDamage = sessionIds.Sum(id => damageByUserId.GetValueOrDefault(id));
            var coverage = JsonSerializer.Serialize(new
            {
                identityResolved = known,
                roundsReconciled,
                combatStatsReconciled,
                combatLogsComplete,
                teamKillsExcluded = teamKills,
                assistThreshold = combatLog.AssistThreshold,
                assists = validLogStats ? "Server log damage ledger; all qualifying contributors" : "Unavailable: complete server combat log required",
                damage = validLogStats && !unknownDamage ? "Effective enemy HP damage from server log health deltas" : "Unavailable: one or more damage observations were incomplete",
                shots = "Unavailable: no stable shot identifier"
            }, Json);
            return new ExtractedPlayerResult(player.Id,
                validCombat ? rounds.Count(x => x.Status == "Completed") : null,
                validCombat ? kills[player.Id] : null, validCombat ? deaths[player.Id] : null,
                validLogStats ? assists : null, validCombat ? headshots[player.Id] : null,
                validLogStats && !unknownDamage ? enemyDamage : null, null, null, coverage);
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
