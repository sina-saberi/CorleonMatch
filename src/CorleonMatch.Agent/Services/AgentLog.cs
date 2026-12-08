using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;

namespace CorleonMatch.Agent.Services;

public sealed record AgentLogEntry(DateTimeOffset Timestamp, string Level, string Message, string Color)
{
    public string Time => Timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
}

// A session-wide, bounded log stream. Producers can write from worker threads;
// collection updates are always dispatched onto the WPF UI thread.
public sealed class AgentLog
{
    private const int Capacity = 1000;
    private readonly Dispatcher _dispatcher;
    private readonly ObservableCollection<AgentLogEntry> _entries = new();

    public AgentLog(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        Entries = new ReadOnlyObservableCollection<AgentLogEntry>(_entries);
    }

    public ReadOnlyObservableCollection<AgentLogEntry> Entries { get; }

    public void Info(string message) => Write("INFO", message, "#8CBFFF");
    public void Success(string message) => Write("OK", message, "#76E4B3");
    public void Warning(string message) => Write("WARN", message, "#F7CB70");
    public void Error(string message) => Write("ERROR", message, "#FF9696");

    private void Write(string level, string message, string color)
    {
        var entry = new AgentLogEntry(DateTimeOffset.UtcNow, level, message, color);
        Dispatch(() =>
        {
            _entries.Add(entry);
            while (_entries.Count > Capacity) _entries.RemoveAt(0);
        });
    }

    public void Clear() => Dispatch(_entries.Clear);

    private void Dispatch(Action action)
    {
        if (_dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished) return;
        if (_dispatcher.CheckAccess()) action();
        else _dispatcher.BeginInvoke(action, DispatcherPriority.Background);
    }
}
