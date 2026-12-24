using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Threading;

namespace CorleonMatch.Agent.Diagnostics;

/// <summary>Records Agent diagnostic activity.</summary>
public sealed record AgentLogEntry(DateTimeOffset Timestamp, string Level, string Message, string Color)
{
    public string Time => Timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
}

// A session-wide, bounded log stream. Producers can write from worker threads;
// collection updates are always dispatched onto the WPF UI thread.
public sealed class AgentLog
{
    private const int Capacity = 1000;
    private static readonly object DiagnosticLock=new();
    private static readonly string DiagnosticFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CorleonMatch","Logs");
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
        if(message.Length>4096)message=message[..4096];
        try {
            lock(DiagnosticLock) {
                Directory.CreateDirectory(DiagnosticFolder);
                var path=Path.Combine(DiagnosticFolder,"agent.log");
                if(File.Exists(path)&&new FileInfo(path).Length>2*1024*1024) {
                    for(int i=3;i>=1;i--) { var source=Path.Combine(DiagnosticFolder,$"agent.{i}.log");if(File.Exists(source))File.Move(source,Path.Combine(DiagnosticFolder,$"agent.{i+1}.log"),true); }
                    File.Move(path,Path.Combine(DiagnosticFolder,"agent.1.log"),true);
                }
                File.AppendAllText(path,$"{DateTimeOffset.UtcNow:O} {level} {message.Replace("\r"," ").Replace("\n"," ")}\n");
            }
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException) { /* Diagnostic storage must not interrupt game control. */ }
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
