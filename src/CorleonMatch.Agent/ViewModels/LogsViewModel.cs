using CorleonMatch.Agent.Commands;
using System.Collections.ObjectModel;

namespace CorleonMatch.Agent.ViewModels;

public sealed record LogPreview(string Time, string Level, string Message, string Color);

public sealed class LogsViewModel : ViewModelBase
{
    public LogsViewModel(Action goBack)
    {
        BackCommand = new RelayCommand(goBack);
        ClearCommand = new RelayCommand(Entries.Clear);
    }

    public RelayCommand BackCommand { get; }
    public RelayCommand ClearCommand { get; }
    public ObservableCollection<LogPreview> Entries { get; } =
    [
        new("20:10:00", "INFO", "Agent initialized (preview)", "#8CBFFF"),
        new("20:10:01", "INFO", "Local configuration loaded", "#8CBFFF"),
        new("20:10:02", "OK", "Game directory located", "#76E4B3"),
        new("20:10:03", "OK", "Tournament configuration cached", "#76E4B3"),
        new("20:10:04", "INFO", "Starting dedicated server", "#8CBFFF"),
        new("20:10:08", "OK", "Server ready on port 27015", "#76E4B3"),
        new("20:11:03", "INFO", "Alpha_jk connected", "#8CBFFF"),
        new("20:12:10", "INFO", "Warmup started: de_inferno", "#8CBFFF"),
        new("20:18:47", "OK", "Official match started", "#76E4B3"),
        new("20:18:48", "OK", "SourceTV recording started", "#76E4B3"),
        new("20:25:09", "WARN", "Bravo_kai disconnected", "#F7CB70"),
        new("20:25:18", "OK", "Bravo_kai reconnected", "#76E4B3"),
        new("20:44:02", "INFO", "Halftime: switching sides", "#8CBFFF"),
        new("20:58:04", "INFO", "Map results cached", "#8CBFFF"),
        new("20:59:10", "WARN", "Upload interrupted; retry scheduled", "#F7CB70"),
        new("20:59:31", "INFO", "Demo upload progress: 68%", "#8CBFFF"),
        new("20:59:42", "OK", "Demo upload acknowledged", "#76E4B3"),
        new("20:59:43", "INFO", "Analysis queued", "#8CBFFF"),
        new("21:00:00", "INFO", "Loading de_dust2", "#8CBFFF"),
        new("21:00:02", "OK", "Map configuration applied", "#76E4B3"),
        new("21:00:05", "INFO", "Warmup started", "#8CBFFF"),
        new("21:00:12", "INFO", "Alpha_ghost connected", "#8CBFFF"),
        new("21:00:13", "INFO", "Bravo_fox connected", "#8CBFFF"),
        new("21:00:16", "OK", "Team assignments verified", "#76E4B3"),
        new("21:02:00", "OK", "Warmup completed", "#76E4B3"),
        new("21:02:01", "OK", "Official recording started", "#76E4B3"),
        new("21:03:15", "INFO", "Round 1 completed; result cached", "#8CBFFF"),
        new("21:04:15", "INFO", "Round 2 completed; result cached", "#8CBFFF"),
        new("21:05:15", "INFO", "Round 3 completed; result cached", "#8CBFFF"),
        new("21:06:15", "INFO", "Round 4 completed; result cached", "#8CBFFF"),
        new("21:07:15", "INFO", "Round 5 completed; result cached", "#8CBFFF"),
        new("21:08:15", "INFO", "Round 6 completed; result cached", "#8CBFFF"),
        new("21:09:15", "INFO", "Round 7 completed; result cached", "#8CBFFF"),
        new("21:10:15", "INFO", "Round 8 completed; result cached", "#8CBFFF"),
        new("21:11:15", "INFO", "Round 9 completed; result cached", "#8CBFFF"),
        new("21:12:15", "INFO", "Round 10 completed; result cached", "#8CBFFF"),
        new("21:13:15", "INFO", "Round 11 completed; result cached", "#8CBFFF"),
        new("21:14:15", "INFO", "Round 12 completed; result cached", "#8CBFFF"),
        new("21:15:15", "INFO", "Round 13 completed; result cached", "#8CBFFF"),
        new("21:16:15", "INFO", "Round 14 completed; result cached", "#8CBFFF"),
        new("21:17:15", "INFO", "Round 15 completed; result cached", "#8CBFFF"),
        new("21:18:15", "INFO", "Round 16 completed; result cached", "#8CBFFF"),
        new("21:19:10", "OK", "Official match completed", "#76E4B3"),
        new("21:19:11", "OK", "SourceTV demo finalized", "#76E4B3"),
        new("21:19:12", "INFO", "Result manifest generated", "#8CBFFF"),
        new("21:19:13", "WARN", "Backend temporarily unavailable", "#F7CB70"),
        new("21:19:15", "INFO", "Pending upload retained locally", "#8CBFFF"),
        new("21:19:20", "OK", "Backend connection restored", "#76E4B3"),
        new("21:19:22", "INFO", "Uploading match artifacts", "#8CBFFF"),
        new("21:19:30", "OK", "Artifact checksum verified", "#76E4B3"),
        new("21:19:31", "OK", "Synchronization complete", "#76E4B3"),
        new("21:19:32", "INFO", "Waiting for next tournament", "#8CBFFF")
    ];
}
