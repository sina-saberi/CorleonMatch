using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.GameClient;
using CorleonMatch.Agent.GameServer;
using CorleonMatch.Agent.Persistence;
using CorleonMatch.Agent.Updates;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Agent.Realtime.Connections;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Threading;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Coordinates durable tournament observation publication.</summary>
public sealed partial class TournamentOperationalCoordinator
{
    /// <summary>Persists observations before publication and skips already acknowledged state.</summary>
    private async Task ReportAsync()
    {
        if(_saved==null||Evidence==null)return;
        var endpoint=Evidence.Phase is "Prepared" or "Warmup" or "Live" or "Paused" or "MapComplete" ? AdvertisedEndpoint(_server?.Port??27015) : "";
        if (_saved.PendingObservation is { } pending) await PublishAsync(pending);
        if (PublishedState is { } published && published.Id == _saved.RunId && published.Phase == Evidence.Phase &&
            published.MapIndex == Evidence.MapIndex && published.Alpha == Evidence.Alpha && published.Bravo == Evidence.Bravo &&
            published.Endpoint == endpoint) return;
        var playerScores = Evidence.Phase == "MapComplete" && AgentWarmupFlow.IsStandalone(_saved.Detail)
            ? await ReadStandaloneScoresAsync()
            : null;
        var observation = new ObserveTournamentRunCommand(_saved.RunId, Evidence.Phase, Evidence.MapIndex,
            _saved.ReportSequence + 1, Evidence.Alpha, Evidence.Bravo, endpoint, playerScores);
        _saved = _saved with { ReportSequence = observation.Sequence, PendingObservation = observation };
        Save();
        await PublishAsync(observation);
    }

    /// <summary>Clears pending evidence only after matching backend acknowledgement.</summary>
    private async Task PublishAsync(ObserveTournamentRunCommand observation)
    {
        PublishedState = await _realtime.ObserveAsync(observation, _lifetime.Token);
        if (PublishedState.Id != observation.RunId || PublishedState.Sequence != observation.Sequence)
        {
            // Abort can win a race against a queued live/final observation. Its
            // authoritative stopped state supersedes that pending observation.
            var fresh = await _api.GetTournamentAsync(_saved!.Detail.Tournament.Id, _lifetime.Token);
            if (PublishedState.Id != observation.RunId || PublishedState.Active || PublishedState.Phase != "Stopped" ||
                fresh.Tournament.Status != "Aborted")
                throw new TournamentOperationException("The backend acknowledged different tournament evidence.");
        }
        _saved = _saved! with { PendingObservation = null };
        Save();
    }
}
