using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.Tournaments;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace CorleonMatch.Agent.Artifacts;

// The preserved map manifests are the durable queue; receipts are scoped to backend and account.
/// <summary>Drains durable artifact manifests and tracks upload receipts.</summary>
public sealed class DemoUploadQueue(AuthenticationClient api, Func<string> storage, Func<string> user, AgentLog log)
{
    internal const string MissingRunState = "Tournament run unavailable on server";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private sealed record Manifest(Guid RunId, string Outcome, ServerEvidence State, Entry[] Artifacts);
    private sealed record Entry(string File, long Bytes, string Sha256);
    private readonly object _stateLock = new();
    private readonly Dictionary<string, UploadMapStatus> _states = [];
    private readonly HashSet<Guid> _missingRuns = [];
    private string _scope = "";
    public event Action? Changed;

    public IReadOnlyList<UploadMapStatus> ReadStatus(Guid runId)
    {
        var owner = user();
        if (string.IsNullOrEmpty(owner) || string.IsNullOrWhiteSpace(storage())) return [];
        var scope = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(api.Origin + "|" + owner))) + Path.Combine(storage(), "artifacts");
        lock (_stateLock) return _scope == scope ? _states.Values.Where(x => x.RunId == runId).ToArray() : [];
    }

    private void Publish(string path, UploadMapStatus state)
    {
        lock (_stateLock) _states[path] = state;
        Changed?.Invoke();
    }

    public void ResetStatus()
    {
        lock (_stateLock) { _states.Clear(); _missingRuns.Clear(); _scope = ""; }
        Changed?.Invoke();
    }

    private static async Task<bool> HasMatchingReceiptAsync(string path, Guid runId, int mapIndex, Entry entry, CancellationToken token)
    {
        if (!File.Exists(path)) return false;
        try
        {
            using var receipt = JsonDocument.Parse(await File.ReadAllTextAsync(path, token));
            var value = receipt.RootElement;
            return value.GetProperty("runId").GetGuid() == runId &&
                value.GetProperty("mapIndex").GetInt32() == mapIndex &&
                value.GetProperty("bytes").GetInt64() == entry.Bytes &&
                string.Equals(value.GetProperty("sha256").GetString(), entry.Sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or FormatException or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task DrainAsync(CancellationToken token)
    {
        if (!await _gate.WaitAsync(0, token)) return;
        try
        {
            var owner = user();
            if (string.IsNullOrEmpty(owner) || string.IsNullOrWhiteSpace(storage())) return;
            var origin = api.Origin;
            var root = Path.Combine(storage(), "artifacts");
            var scope = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(origin + "|" + owner)));
            if (_scope != scope + root) { ResetStatus(); _scope = scope + root; }
            if (!Directory.Exists(root)) return;
            foreach (var path in Directory.EnumerateFiles(root, "manifest.json", SearchOption.AllDirectories))
            {
                UploadMapStatus? status = null;
                token.ThrowIfCancellationRequested();
                if (owner != user() || origin != api.Origin) return;
                try
                {
                    lock (_stateLock)
                        if (_states.TryGetValue(path, out var previous) && previous.State == MissingRunState) continue;
                    if (new FileInfo(path).Length > 2 * 1024 * 1024) continue;
                    var manifest = JsonSerializer.Deserialize<Manifest>(await File.ReadAllTextAsync(path, token), Json);
                    if (manifest is null || manifest.Outcome != "MapComplete" || manifest.State.RunId != manifest.RunId) continue;
                    var manifestBytes = await File.ReadAllBytesAsync(path, token);
                    var manifestEntry = new Entry("manifest.json", manifestBytes.LongLength, Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant());
                    status = new(manifest.RunId, manifest.State.MapIndex, (manifest.Artifacts?.Length ?? 0) + 1, 0,
                        0, 0, 0, "", "Checking uploads");
                    if (manifest.Artifacts is null || manifest.Artifacts.Length is < 1 or > 256 ||
                        manifest.Artifacts.Any(x => x is null || string.IsNullOrWhiteSpace(x.File) || string.IsNullOrWhiteSpace(x.Sha256) || x.Bytes <= 0) ||
                        manifest.Artifacts.Select(x => x.File).Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Artifacts.Length ||
                        manifest.Artifacts.Any(x => x.File.Equals("manifest.json", StringComparison.OrdinalIgnoreCase)))
                        throw new IOException("Manifest contains invalid or duplicate entries.");
                    if (manifest.Artifacts.Count(x => x.File == $"corleon_{manifest.RunId}_{manifest.State.MapIndex}.dem") != 1)
                        throw new IOException("Manifest must contain exactly one official demo.");
                    status = new(manifest.RunId, manifest.State.MapIndex, manifest.Artifacts.Length + 1, 0,
                        manifest.Artifacts.Sum(x => x.Bytes) + manifestBytes.LongLength, 0, 0, "", "Checking uploads");
                    Publish(path, status);
                    foreach (var entry in manifest.Artifacts.Append(manifestEntry))
                    {
                        var isDemo = entry.File == $"corleon_{manifest.RunId}_{manifest.State.MapIndex}.dem";
                        if ((!isDemo && !System.Text.RegularExpressions.Regex.IsMatch(entry.File, @"\A(?:manifest\.json|console\.log|[lL][0-9]{7}\.log)\z", System.Text.RegularExpressions.RegexOptions.CultureInvariant)) ||
                            entry.Sha256.Length != 64 || !entry.Sha256.All(Uri.IsHexDigit))
                            throw new IOException("Manifest contains an invalid evidence entry.");
                        var folder = Path.GetDirectoryName(path)!;
                        var file = Path.Combine(folder, entry.File);
                        var receiptFolder = Path.Combine(root, manifest.RunId.ToString("N"), "upload-receipts");
                        var receiptSuffix = isDemo ? "" : "-" + entry.File;
                        var receiptPath = Path.Combine(receiptFolder, $"{scope}-{manifest.State.MapIndex}-{entry.Sha256.ToLowerInvariant()}{receiptSuffix}.json");
                        if (await HasMatchingReceiptAsync(receiptPath, manifest.RunId, manifest.State.MapIndex, entry, token))
                        {
                            status = status with { Confirmed = status.Confirmed + 1 };
                            Publish(path, status);
                            continue;
                        }
                        bool missingRun;
                        lock (_stateLock) missingRun = _missingRuns.Contains(manifest.RunId);
                        if (missingRun)
                        {
                            status = status with { State = MissingRunState };
                            break;
                        }
                        await using var verify = File.OpenRead(file);
                        if (verify.Length != entry.Bytes || !string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(verify, token)), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            throw new IOException("Preserved evidence no longer matches its manifest.");
                        verify.Position = 0;
                        if (owner != user() || origin != api.Origin) return;
                        log.Info($"Uploading {entry.File} for map {manifest.State.MapIndex + 1} ({entry.Bytes:N0} bytes).");
                        status = status with { FileName = entry.File, FileBytes = entry.Bytes, SentBytes = 0, State = "Uploading" };
                        Publish(path, status);
                        var current = status;
                        var receipt = await api.UploadDemoAsync(manifest.RunId, manifest.State.MapIndex, entry.Sha256, entry.Bytes, verify, token, isDemo ? null : entry.File,
                            sent =>
                            {
                                if (owner == user() && origin == api.Origin)
                                    Publish(path, current with { SentBytes = sent, State = sent == entry.Bytes ? "Confirming upload" : "Uploading" });
                            });
                        if (owner != user() || origin != api.Origin) return;
                        if (receipt is null)
                        {
                            lock (_stateLock)
                            {
                                if (_scope != scope + root) return;
                                _missingRuns.Add(manifest.RunId);
                            }
                            log.Warning($"The server could not find tournament run {manifest.RunId}. Captures are kept locally.");
                            status = status with { State = MissingRunState, SentBytes = 0 };
                            break;
                        }
                        Directory.CreateDirectory(receiptFolder);
                        var temp = receiptPath + ".tmp";
                        await File.WriteAllTextAsync(temp, receipt, token);
                        File.Move(temp, receiptPath, true);
                        status = status with { Confirmed = status.Confirmed + 1, SentBytes = 0, FileBytes = 0, FileName = "", State = "Checking uploads" };
                        Publish(path, status);
                        log.Success($"{entry.File} upload confirmed for map {manifest.State.MapIndex + 1}.");
                    }
                    Publish(path, status.State == MissingRunState ? status : status with { State = "Uploads confirmed" });
                }
                catch (HttpRequestException e) when (e.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Conflict)
                {
                    if (status is not null) Publish(path, status with { State = "Upload deferred", SentBytes = 0 });
                    log.Warning("Demo upload deferred: " + e.StatusCode);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException or KeyNotFoundException or FormatException or HttpRequestException or OperationCanceledException)
                {
                    if (status is not null) Publish(path, status with { State = "Upload deferred", SentBytes = 0 });
                    if (e is OperationCanceledException && token.IsCancellationRequested) throw;
                    log.Warning("Demo upload deferred: " + e.Message);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException or InvalidOperationException)
        { log.Warning("Demo upload queue will retry: " + e.Message); }
        finally { _gate.Release(); }
    }
}
