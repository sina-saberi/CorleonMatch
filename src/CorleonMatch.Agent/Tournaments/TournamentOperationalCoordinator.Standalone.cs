using System.IO;
using System.Net.Sockets;
using System.Text.Json;
using CorleonMatch.Agent.GameServer;
using CorleonMatch.Realtime.Contracts.Commands;

namespace CorleonMatch.Agent.Tournaments;

public sealed partial class TournamentOperationalCoordinator
{
    private async Task ConfigureCssdmAsync(string map, bool standalone)
    {
        var detail = _saved!.Detail;
        var weapons = DeathmatchEquipment.AllowedFirearms(standalone ? null : detail.WarmupWeapons, detail.RestrictedWeapons);
        if (!standalone && weapons.Length == 0) throw new TournamentOperationException("Warmup requires at least one unrestricted firearm.");
        var version = await _server!.CommandAsync("cssdm_version", _lifetime.Token);
        if (!version.Contains("2.1.6", StringComparison.Ordinal))
        {
            // Bootstrap the extension before the first map endpoint is published.
            var original = await ReadMapSerialAsync(_lifetime.Token);
            foreach (var plugin in TournamentServerProvisioner.DeathmatchPlugins)
            {
                var response = await _server.CommandAsync($"sm plugins load disabled/cssdm/{plugin}.smx", _lifetime.Token);
                if (response.Contains("failed", StringComparison.OrdinalIgnoreCase))
                    throw new TournamentOperationException($"CSS:DM could not load {plugin}.");
            }
            version = await _server.CommandAsync("cssdm_version", _lifetime.Token);
            if (!version.Contains("2.1.6", StringComparison.Ordinal))
                throw new TournamentOperationException("The bundled CSS:DM extension did not load on the server.");
            await ReloadDeathmatchMapAsync(map, original);
            _log.Info("CSS:DM initialized on the owned server.");
        }
        await _server.CommandAsync("cssdm_enabled 0", _lifetime.Token);
        var pool = weapons.Length == 0 ? "none" : string.Join(',', weapons);
        var equipment = await _server.CommandAsync("cm_dm_equipment " + pool, _lifetime.Token);
        if (!equipment.Split('\n', StringSplitOptions.TrimEntries).Contains($"CM_DM_EQUIPMENT {weapons.Length}"))
            throw TournamentOperationException.FromServerReply(equipment, "CSS:DM did not accept the match weapon pool.");
    }

    private async Task ReloadDeathmatchMapAsync(string map, int original)
    {
        try { await _server!.CommandAsync("changelevel " + map, _lifetime.Token); }
        catch (Exception error) when (error is IOException or SocketException or OperationCanceledException)
        {
            // The old RCON connection can close while the new map loads.
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        while (true)
        {
            await Task.Delay(500, timeout.Token);
            try
            {
                if (await ReadMapSerialAsync(timeout.Token) > original) return;
            }
            catch (Exception error) when (error is IOException or SocketException)
            {
                if (_server!.HasExited) throw;
            }
        }
    }

    private async Task<int> ReadMapSerialAsync(CancellationToken token)
    {
        var reply = await _server!.CommandAsync("cm_map_serial", token);
        const string prefix = "CM_MAP_SERIAL ";
        var line = reply.Split('\n', StringSplitOptions.TrimEntries)
            .SingleOrDefault(item => item.StartsWith(prefix, StringComparison.Ordinal));
        return line is not null && int.TryParse(line.AsSpan(prefix.Length), out var serial)
            ? serial : throw new TournamentOperationException("The server could not confirm the CSS:DM map load.");
    }

    private async Task StartStandaloneWhenReadyAsync(ServerEvidence state)
    {
        if (state.Phase != "Prepared" || _saved!.RequestedStartMapIndex != state.MapIndex) return;
        // Standalone sessions accept late roster admission. A replay in
        // Restarting or Live is impossible, even if the RCON reply was lost.
        var response = await _server!.CommandAsync("cm_start", _lifetime.Token);
        if (response.Contains("CM_WAITING_FOR_ROSTER", StringComparison.Ordinal)) return;
        if (response.Contains("CM_ERROR", StringComparison.Ordinal))
        {
            _saved = _saved with { RequestedStartMapIndex = null };
            Save();
            throw TournamentOperationException.FromServerReply(response, "The game server rejected this match.");
        }
        var confirmed = await ReadStateAsync();
        if (confirmed.Phase is not ("Restarting" or "Live"))
            throw new TournamentOperationException("The server has not confirmed match start.");
        MarkStandaloneStarted(confirmed);
    }

    private void MarkStandaloneStarted(ServerEvidence state)
    {
        _saved = _saved! with { RequestedStartMapIndex = null, OfficialStartMapIndex = state.MapIndex };
        Save();
    }

    private async Task<SessionPlayerScore[]> ReadStandaloneScoresAsync()
    {
        var response = await _server!.CommandAsync("cm_scores", _lifetime.Token);
        var lines = response.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        const string prefix = "CM_SCORE ";
        var scores = lines.Where(line => line.StartsWith(prefix, StringComparison.Ordinal))
            .Select(line => JsonSerializer.Deserialize<SessionPlayerScore>(line[prefix.Length..], Json) ??
                throw new TournamentOperationException("The server returned an invalid player score.")).ToArray();
        if ((scores.Length == 0 && Evidence?.Phase != "Stopped") || !lines.Contains($"CM_SCORES_END {scores.Length}") ||
            scores.Select(score => score.UserId).Distinct(StringComparer.Ordinal).Count() != scores.Length ||
            scores.Any(score => score.Kills < 0 || score.Deaths < 0 ||
                !_saved!.Detail.Roster.Any(player => player.UserId == score.UserId)))
            throw new TournamentOperationException("The server did not confirm the full match report.");
        return scores;
    }
}
