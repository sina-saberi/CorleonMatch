using System.Windows;
using System.Windows.Controls;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using CorleonMatch.Agent.ViewModels;
using CorleonMatch.Agent.Localization;

namespace CorleonMatch.Agent.Views;

public partial class SettingsView : UserControl
{
    private SettingsViewModel? _observed;

    public SettingsView()
    {
        InitializeComponent();
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
        DataContextChanged += (_, _) => { if (IsLoaded) Attach(); };
    }

    private void Attach()
    {
        Detach();
        _observed = DataContext as SettingsViewModel;
        if (_observed is not null) _observed.PropertyChanged += OnSettingsChanged;
        UpdateSpin();
    }

    private void Detach()
    {
        if (_observed is not null) _observed.PropertyChanged -= OnSettingsChanged;
        _observed = null;
        RefreshRotation.BeginAnimation(RotateTransform.AngleProperty, null);
        RefreshRotation.Angle = 0;
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.IsSearching)) UpdateSpin();
    }

    private void UpdateSpin()
    {
        if (_observed?.IsSearching == true)
        {
            RefreshRotation.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation
            {
                From = 0,
                To = 360,
                Duration = new Duration(TimeSpan.FromMilliseconds(850)),
                RepeatBehavior = RepeatBehavior.Forever
            });
        }
        else
        {
            RefreshRotation.BeginAnimation(RotateTransform.AngleProperty, null);
            RefreshRotation.Angle = 0;
        }
    }

    private void BrowseGame_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
            Browse(vm.GamePath, path => vm.GamePath = path);
    }

    private void BrowseStorage_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
            Browse(vm.StoragePath, path => vm.StoragePath = path);
    }

    private void Browse(string currentPath, Action<string> setPath)
    {
        var dialog = new OpenFolderDialog { Title = AgentLocalization.Instance.Translate("Select folder") };
        if (System.IO.Directory.Exists(currentPath)) dialog.InitialDirectory = currentPath;
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) setPath(dialog.FolderName);
    }
}
