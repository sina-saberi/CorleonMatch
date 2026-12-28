using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace CorleonMatch.Agent;

public partial class App : System.Windows.Application
{
    private Mutex? _instance;
    private bool _ownsInstance;
    private EventWaitHandle? _activate;
    private RegisteredWaitHandle? _activationWait;

    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Length is 1 or 2 && e.Args[0] == GameServer.ServerDependencyInstaller.Argument)
        {
            var log = new Diagnostics.AgentLog(Dispatcher);
            Shutdown(GameServer.ServerDependencyInstaller.Run(log.Info, log.Error, e.Args.ElementAtOrDefault(1)));
            return;
        }
        if (e.Args.Length > 0 && e.Args[0] == Updates.PortableAgentUpdater.HelperArgument)
        {
            Shutdown(Updates.PortableAgentUpdater.RunHelper(e.Args));
            return;
        }
        // Connect-only elevated helper bypasses the normal single-instance/UI path.
        if (e.Args.Length > 0 && e.Args[0] == GameClient.GameClientCommand.HelperArgument)
        {
            Shutdown(GameClient.GameClientCommand.RunHelper(e.Args));
            return;
        }
        base.OnStartup(e);
        // Local namespace scopes the instance to this interactive Windows session.
        const string name = @"Local\CorleonMatch.Agent.v1";
        _instance = new Mutex(false, name);
        try { _ownsInstance = _instance.WaitOne(0); }
        catch (AbandonedMutexException) { _ownsInstance = true; }

        if (!_ownsInstance)
        {
            // The first process may still be creating its activation event.
            for (var attempt = 0; attempt < 40; attempt++)
            {
                try
                {
                    using var signal = EventWaitHandle.OpenExisting(name + ".Activate");
                    signal.Set();
                    Shutdown();
                    return;
                }
                catch (WaitHandleCannotBeOpenedException) { Thread.Sleep(50); }
            }
            System.Windows.MessageBox.Show("CorleonMatch Agent is already running.", "CorleonMatch Agent");
            Shutdown();
            return;
        }

        _activate = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".Activate");
        if (Updates.PortableAgent.IsPortable && string.IsNullOrWhiteSpace(Updates.PortableAgent.ConfiguredEndpoint))
        {
            Localization.AgentLocalization.Instance.Initialize();
            if (new Views.BackendAddressWindow().ShowDialog() != true) { Shutdown(); return; }
        }
        var window = new MainWindow();
        MainWindow = window;
        _activationWait = ThreadPool.RegisterWaitForSingleObject(_activate,
            (_, _) =>
            {
                if (!Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke(
                    DispatcherPriority.Normal,
                    new Action(window.RestoreFromTray)
                );
            },
            null,
            Timeout.Infinite,
            false
        );
        SessionEnding += (_, _) => window.AllowSystemShutdown();
        window.Show();
        if (e.Args.Length > 0 && e.Args[0] == "--cleanup-update") _ = Updates.PortableAgentUpdater.CleanupAsync(e.Args);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _activationWait?.Unregister(null);
        _activate?.Dispose();
        if (_ownsInstance) _instance?.ReleaseMutex();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
