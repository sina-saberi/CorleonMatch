using System.Windows;
using CorleonMatch.Agent.Desktop;
using CorleonMatch.Agent.Localization;
using CorleonMatch.Agent.Updates;

namespace CorleonMatch.Agent.Views;

public partial class BackendAddressWindow : Window
{
    public BackendAddressWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowTitleBarTheme.Apply(this);
        Address.Focus();
    }

    private void AddressChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (Error is not null) Error.Visibility = Visibility.Collapsed;
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        var value = Address.Text.Trim();
        if (!PortableAgent.IsValidEndpoint(value))
        {
            Error.Text = AgentLocalization.Instance.Translate("Enter a valid server address.");
            Error.Visibility = Visibility.Visible;
            return;
        }
        try { PortableAgent.SaveEndpoint(value); DialogResult = true; }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
        {
            Error.Text = AgentLocalization.Instance.Translate("The server address could not be saved.");
            Error.Visibility = Visibility.Visible;
        }
    }
}
