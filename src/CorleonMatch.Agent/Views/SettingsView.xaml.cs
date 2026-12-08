using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using CorleonMatch.Agent.ViewModels;
using CorleonMatch.Agent.Services;

namespace CorleonMatch.Agent.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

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
