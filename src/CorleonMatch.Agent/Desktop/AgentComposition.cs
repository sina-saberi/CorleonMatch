using System.Windows.Threading;
using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.Realtime.Connections;
using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Agent.ViewModels;

namespace CorleonMatch.Agent.Desktop;

/// <summary>Composes the single-window Agent runtime with shared authentication and realtime services.</summary>
internal static class AgentComposition
{
    /// <summary>
    /// Creates the shell on its UI dispatcher. Runtime factories receive live settings and identity
    /// accessors rather than capturing startup values. The shell retains its existing shutdown ownership.
    /// </summary>
    internal static MainWindowViewModel CreateShell(AgentLog log, Dispatcher dispatcher)
    {
        var authentication = new AuthenticationClient();
        var realtime = new AgentRealtimeConnection(authentication, dispatcher);
        return new MainWindowViewModel(log, authentication, realtime,
            (game, storage, user) => new TournamentOperationalCoordinator(authentication, realtime, game, storage, user, log),
            (storage, user) => new DemoUploadQueue(authentication, storage, user, log)
        );
    }
}
