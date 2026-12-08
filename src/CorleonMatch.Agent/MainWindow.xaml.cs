using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using CorleonMatch.Agent.ViewModels;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        AgentLocalization.Instance.Initialize();
        var log = new AgentLog(Dispatcher);
        _viewModel = new MainWindowViewModel(log);
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += OnLoaded;
        SourceInitialized += (_, _) => ApplyTitleBarTheme();
        Closed += (_, _) => _viewModel.Dispose();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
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
