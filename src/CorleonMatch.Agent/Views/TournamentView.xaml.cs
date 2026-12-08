using System.Windows;
using CorleonMatch.Agent.ViewModels;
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

    private void Roster_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (AlphaScroll is null || BravoScroll is null || e.VerticalChange == 0)
            return;

        var source = (ScrollViewer)sender;
        var target = ReferenceEquals(source, AlphaScroll) ? BravoScroll : AlphaScroll;
        var offset = Math.Min(source.VerticalOffset, target.ScrollableHeight);
        if (Math.Abs(target.VerticalOffset - offset) > 0.5)
            target.ScrollToVerticalOffset(offset);
    }
    // A complete two-line phase row requires 42 device-independent pixels.
    private const double PhaseRowHeight = 42;

    private void PhaseViewport_SizeChanged(object sender, SizeChangedEventArgs e) => UpdatePhaseCapacity();
    private void PhaseViewport_Loaded(object sender, RoutedEventArgs e) => UpdatePhaseCapacity();
    private void PhaseViewport_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdatePhaseCapacity();

    private void UpdatePhaseCapacity()
    {
        if (PhaseViewport is null || DataContext is not TournamentViewModel vm) return;
        vm.SetVisiblePhaseCount((int)Math.Floor(PhaseViewport.ActualHeight / PhaseRowHeight));
    }
}
