using System.IO;
using System.Text.Json;
using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.Localization;

namespace CorleonMatch.Agent.ViewModels;

public sealed class TransferStatusViewModel(DemoUploadQueue uploads, Func<string?> storage) : ViewModelBase
{
    private Guid? _runId;
    private bool _reading;
    private int _files;
    private bool _cacheReadable = true;
    private string _cacheValue = "No saved captures", _cacheDetail = "Waiting for map completion";
    private string _uploadValue = "No queued files", _uploadDetail = "Waiting for map completion";
    private double _progress;
    private bool _indeterminate;

    public string CacheValue { get => _cacheValue; private set => SetProperty(ref _cacheValue, value); }
    public string CacheDetail { get => _cacheDetail; private set => SetProperty(ref _cacheDetail, value); }
    public string UploadValue { get => _uploadValue; private set => SetProperty(ref _uploadValue, value); }
    public string UploadDetail { get => _uploadDetail; private set => SetProperty(ref _uploadDetail, value); }
    public double Progress { get => _progress; private set => SetProperty(ref _progress, value); }
    public bool IsIndeterminate { get => _indeterminate; private set => SetProperty(ref _indeterminate, value); }

    private static string T(string value) => AgentLocalization.Instance.Translate(value);
    private static string N(int value) => AgentLocalization.Instance.FormatCount(value);

    public async Task RefreshAsync(Guid? runId)
    {
        if (_runId != runId)
        {
            _runId = runId;
            _files = 0;
            CacheValue = T("Checking captures");
            CacheDetail = T("Reading local storage");
        }
        RefreshUploads();
        if (_reading) return;
        _reading = true;
        var root = storage();
        try
        {
            var result = await Task.Run(() => ReadCaptures(root, runId));
            if (_runId != runId || root != storage()) return;
            _files = result.Files;
            _cacheReadable = result.Readable;
            CacheValue = T(result.State);
            CacheDetail = result.Readable && result.Files > 0
                ? $"{N(result.Files)} {T("files")} · {AgentLocalization.Instance.FormatBytes(result.Bytes)}"
                : T(result.Detail);
            RefreshUploads();
        }
        finally { _reading = false; }
    }

    private static (int Files, long Bytes, bool Readable, string State, string Detail) ReadCaptures(string? root, Guid? runId)
    {
        if (root is null || !Directory.Exists(root)) return (0, 0, false, "Storage unavailable", "Check storage settings");
        if (runId is null) return (0, 0, true, "No saved captures", "No tournament run");
        try
        {
            var folder = Path.Combine(root, "artifacts", runId.Value.ToString("N"));
            if (!Directory.Exists(folder)) return (0, 0, true, "No saved captures", "Waiting for map completion");
            var files = 0;
            long bytes = 0;
            foreach (var manifest in Directory.EnumerateFiles(folder, "manifest.json", SearchOption.AllDirectories))
            {
                if (new FileInfo(manifest).Length > 2 * 1024 * 1024) throw new IOException("Capture manifest too large.");
                using var json = JsonDocument.Parse(File.ReadAllText(manifest));
                foreach (var entry in json.RootElement.GetProperty("artifacts").EnumerateArray())
                {
                    var name = entry.GetProperty("file").GetString();
                    if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name) throw new IOException("Invalid capture path.");
                    var file = new FileInfo(Path.Combine(Path.GetDirectoryName(manifest)!, name));
                    if (!file.Exists || file.Length != entry.GetProperty("bytes").GetInt64())
                        return (files, bytes, false, "Capture needs attention", "Saved file missing or changed");
                    files++;
                    bytes += file.Length;
                }
            }
            return (files, bytes, true, files == 0 ? "No saved captures" : "Saved locally", "Waiting for map completion");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException)
        {
            return (0, 0, false, "Cache unavailable", "Cannot read saved captures");
        }
    }

    public void RefreshUploads()
    {
        var maps = _runId is { } run ? uploads.ReadStatus(run) : [];
        var total = maps.Sum(x => x.Files);
        var confirmed = maps.Sum(x => x.Confirmed);
        var active = maps.FirstOrDefault(x => x.State is "Uploading" or "Confirming upload");
        var missingRun = maps.Any(x => x.State == DemoUploadQueue.MissingRunState);
        var deferred = maps.Any(x => x.State == "Upload deferred");
        Progress = total == 0 ? 0 : 100d * confirmed / total;
        IsIndeterminate = false;
        if (active is not null)
        {
            UploadValue = T(active.State);
            UploadDetail = $"{AgentLocalization.Instance.FormatBytes(active.SentBytes)} / {AgentLocalization.Instance.FormatBytes(active.FileBytes)}";
            Progress = active.FileBytes == 0 ? 0 : 100d * active.SentBytes / active.FileBytes;
            IsIndeterminate = active.State == "Confirming upload";
        }
        else if (total > 0)
        {
            UploadValue = T(missingRun ? DemoUploadQueue.MissingRunState : deferred ? "Upload deferred" : confirmed == total ? "Uploads confirmed" : "Checking uploads");
            UploadDetail = missingRun ? T("Saved locally") : $"{N(confirmed)} / {N(total)} {T("files confirmed")}";
            IsIndeterminate = !missingRun && !deferred && confirmed != total;
        }
        else
        {
            UploadValue = T(!_cacheReadable ? "Upload status unavailable" : _files > 0 ? "Awaiting upload check" : "No queued files");
            UploadDetail = T(!_cacheReadable ? "Check local captures" : _files > 0 ? "Completed maps upload automatically" : "Waiting for map completion");
        }
    }
}
