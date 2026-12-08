using System.Windows.Controls;

namespace CorleonMatch.Agent.Views;

public partial class TournamentView : UserControl
{
    public TournamentView()
    {
        InitializeComponent();
        var version = typeof(TournamentView).Assembly.GetName().Version;
        VersionLabel.Text = version is null ? "" : $"v{version.ToString(3)}";
    }
}
