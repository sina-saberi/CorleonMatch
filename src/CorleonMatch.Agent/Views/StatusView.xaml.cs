using System.Windows.Controls;

namespace CorleonMatch.Agent.Views;

public partial class StatusView : UserControl
{
    public StatusView()
    {
        InitializeComponent();
        var version = typeof(StatusView).Assembly.GetName().Version;
        VersionLabel.Text = version is null ? "" : $"v{version.ToString(3)}";
    }
}
