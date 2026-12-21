using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using CorleonMatch.Agent.ViewModels;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly AgentLog _log;
    private readonly AgentTray _tray;
    private bool _allowExit;
    private bool _shownHideNotice;
    private readonly CancellationTokenSource _updateLifetime = new();
    private readonly System.Windows.Threading.DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromMinutes(1) };
    private bool _checkingUpdate;
    private string? _offeredVersion;

    public MainWindow()
    {
        AgentLocalization.Instance.Initialize();
        _log = new AgentLog(Dispatcher);
        _viewModel = new MainWindowViewModel(_log);
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += OnLoaded;
        SourceInitialized += (_, _) => ApplyTitleBarTheme();
        _tray = new AgentTray(RestoreFromTray,
            () => { RestoreFromTray(); _viewModel.OpenTrayLogs(); },
            () => { RestoreFromTray(); _viewModel.OpenTraySettings(); },
            RequestExit, _viewModel.GetTrayState);
        Closing += (_, e) =>
        {
            if (_allowExit) return;
            e.Cancel = true;
            Hide();
            _log.Info("Agent window hidden to system tray.");
            if (!_shownHideNotice)
            {
                _shownHideNotice = true;
                _tray.NotifyHidden();
            }
        };
        Closed += (_, _) =>
        {
            _updateTimer.Stop();
            _updateLifetime.Cancel();
            _tray.Dispose();
            _viewModel.Dispose();
        };
    }

    internal void RestoreFromTray()
    {
        if (_allowExit) return;
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    internal void AllowSystemShutdown() => _allowExit = true;

    private async void RequestExit()
    {
        if (_allowExit) return;
        // Until real server ownership is implemented this is a preview-state guard.
        // Replace it with the operational match coordinator's shutdown policy.
        if (_viewModel.HasActiveTournament)
        {
            RestoreFromTray();
            if (System.Windows.MessageBox.Show(this,
                AgentLocalization.Instance.Translate("Stop the active tournament, preserve its recordings, and exit CorleonMatch Agent?"),
                AgentLocalization.Instance.Translate("Exit Agent"), MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) != MessageBoxResult.Yes) return;
        }
        if(!await _viewModel.Operations.StopAsync())return;
        _allowExit = true;
        _log.Info("Agent exit requested.");
        System.Windows.Application.Current.Shutdown();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
        if (PortableAgent.IsPortable)
        {
            _updateTimer.Tick += async (_, _) => await CheckUpdateAsync();
            _updateTimer.Start();
            await CheckUpdateAsync();
        }
    }

    private async Task CheckUpdateAsync()
    {
        if (_allowExit || _checkingUpdate || !_viewModel.CanUpdate) return;
        _checkingUpdate = true;
        string? staged = null;
        var accepted = false;
        try
        {
            var token = _updateLifetime.Token;
            var release = await _viewModel.GetLatestReleaseAsync(token);
            if (release is null || !PortableAgentUpdater.IsNewer(release) || release.Version == _offeredVersion || !_viewModel.CanUpdate) return;
            RestoreFromTray();
            var localization = AgentLocalization.Instance;
            _offeredVersion = release.Version;
            accepted = System.Windows.MessageBox.Show(this,
                string.Format(localization.Translate("Download and apply Agent version {0}? The Agent will restart."), release.Version),
                localization.Translate("Agent update available"), MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) == MessageBoxResult.Yes;
            if (!accepted) return;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromMinutes(15));
            staged = await _viewModel.StageReleaseAsync(release, timeout.Token);
            if (!_viewModel.TryBeginUpdate()) { _offeredVersion = null; return; }
            IsEnabled = false;
            PortableAgentUpdater.BeginReplacement(staged);
            staged = null;
            _allowExit = true;
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception e) when (e is System.Net.Http.HttpRequestException or System.IO.IOException or UnauthorizedAccessException or
            OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            if (!_allowExit && !_updateLifetime.IsCancellationRequested)
            {
                _log.Warning("Agent update check or download failed: " + e.Message);
                if (accepted)
                {
                    _viewModel.CancelUpdate();
                    IsEnabled = true;
                    System.Windows.MessageBox.Show(this, AgentLocalization.Instance.Translate("The Agent update failed. You can try again later."),
                        AgentLocalization.Instance.Translate("Agent update available"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    _offeredVersion = null;
                }
            }
        }
        finally
        {
            if (staged is not null) PortableAgentUpdater.TryDelete(staged);
            _checkingUpdate = false;
        }
    }

    private void ApplyTitleBarTheme()
    {
        var handle = new WindowInteropHelper(this).Handle;
        int darkMode = 1;
        if (DwmSetWindowAttribute(handle, 20, ref darkMode, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, 19, ref darkMode, sizeof(int));

        // Windows 11 supports explicit caption, border and text colors.
        // Unsupported attributes on older versions leave the native chrome intact.
        int caption = 0x0017110D;
        int border = 0x003C322B;
        int text = 0x00F5F3F1;
        DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
        DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
        DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
