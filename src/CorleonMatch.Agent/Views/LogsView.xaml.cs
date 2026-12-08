using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CorleonMatch.Agent.ViewModels;

namespace CorleonMatch.Agent.Views;

public partial class LogsView : UserControl
{
    private INotifyCollectionChanged? _entries;
    private bool _follow = true;

    public LogsView()
    {
        InitializeComponent();
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
        DataContextChanged += (_, _) => { if (IsLoaded) Attach(); };
    }

    private void Attach()
    {
        Detach();
        _entries = (DataContext as LogsViewModel)?.Entries;
        if (_entries is not null) _entries.CollectionChanged += OnEntriesChanged;
        _follow = true;
        FollowTail();
    }

    private void Detach()
    {
        if (_entries is not null) _entries.CollectionChanged -= OnEntriesChanged;
        _entries = null;
    }

    private void OnEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset) _follow = true;
        if (_follow) FollowTail();
    }

    private void FollowTail() => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
    {
        if (IsLoaded && _follow) LogScroll.ScrollToEnd();
    }));

    private void LogScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0)
            _follow = LogScroll.ScrollableHeight - LogScroll.VerticalOffset <= 12;
    }
}
