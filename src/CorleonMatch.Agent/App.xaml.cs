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
        string[] arguments;
        try
        {
            var startup = AgentElevation.ReadStartupArguments(e.Args);
            arguments = startup.Arguments;
            if (startup.BackendOrigin is { } origin)
                Environment.SetEnvironmentVariable("CORLEONMATCH_API_URL", origin, EnvironmentVariableTarget.Process);
        }
        catch (ArgumentException)
        {
            Localization.AgentLocalization.Instance.Initialize();
            System.Windows.MessageBox.Show(Localization.AgentLocalization.Instance.Translate("Enter a valid server address."),
                "CorleonMatch Agent", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        // Portable builds already request elevation in their executable manifest.
        // Debug/framework-dependent launches must request the same approval before
        // settings detection, dependency repair, or an operational checkpoint starts.
        if (!AgentElevation.IsAdministrator())
        {
            var log = new Diagnostics.AgentLog(Dispatcher);
            try
            {
                log.Info("Requesting Windows administrator approval for the Agent.");
                var exitCode = AgentElevation.Relaunch(arguments,
                    waitForExit: arguments.FirstOrDefault() == GameServer.ServerDependencyInstaller.Argument);
                if (exitCode is null)
                {
                    log.Warning("Administrator approval was cancelled; the Agent did not start.");
                    Localization.AgentLocalization.Instance.Initialize();
                    System.Windows.MessageBox.Show(Localization.AgentLocalization.Instance.Translate(
                        "Administrator permission was not granted. Start the Agent again to approve the Windows prompt."),
                        "CorleonMatch Agent", MessageBoxButton.OK, MessageBoxImage.Information);
                    Shutdown(1);
                    return;
                }
                Shutdown(exitCode.Value);
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or System.IO.IOException or InvalidOperationException or ArgumentException)
            {
                log.Error("The Agent could not request administrator approval: " + error.Message);
                Localization.AgentLocalization.Instance.Initialize();
                System.Windows.MessageBox.Show(Localization.AgentLocalization.Instance.Translate(
                    "The Agent could not request administrator permission. Start CorleonMatch.Agent.exe as administrator."),
                    "CorleonMatch Agent", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
            return;
        }
        if (arguments.Length is 1 or 2 && arguments[0] == GameServer.ServerDependencyInstaller.Argument)
        {
            var log = new Diagnostics.AgentLog(Dispatcher);
            Shutdown(GameServer.ServerDependencyInstaller.Run(log.Info, log.Error, arguments.ElementAtOrDefault(1)));
            return;
        }
        if (arguments.Length > 0 && arguments[0] == Updates.PortableAgentUpdater.HelperArgument)
        {
            Shutdown(Updates.PortableAgentUpdater.RunHelper(arguments));
            return;
        }
        // Connect-only elevated helper bypasses the normal single-instance/UI path.
        if (arguments.Length > 0 && arguments[0] == GameClient.GameClientCommand.HelperArgument)
        {
            Shutdown(GameClient.GameClientCommand.RunHelper(arguments));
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
        if (string.IsNullOrWhiteSpace(Updates.PortableAgent.ConfiguredEndpoint))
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
        if (arguments.Length > 0 && arguments[0] == "--cleanup-update") _ = Updates.PortableAgentUpdater.CleanupAsync(arguments);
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
