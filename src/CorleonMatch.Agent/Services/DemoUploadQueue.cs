using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace CorleonMatch.Agent.Services;

// The preserved map manifests are the durable queue; receipts are scoped to backend and account.
public sealed class DemoUploadQueue(AuthenticationClient api, Func<string> storage, Func<string> user, AgentLog log)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private sealed record Manifest(Guid RunId, string Outcome, ServerEvidence State, Entry[] Artifacts);
    private sealed record Entry(string File, long Bytes, string Sha256);

    public async Task DrainAsync(CancellationToken token)
    {
        if (!await _gate.WaitAsync(0, token)) return;
        try
        {
            var owner = user();
            if (string.IsNullOrEmpty(owner) || string.IsNullOrWhiteSpace(storage())) return;
            var origin = api.Origin;
            var root = Path.Combine(storage(), "artifacts");
            if (!Directory.Exists(root)) return;
            var scope = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(origin + "|" + owner)));
            foreach (var path in Directory.EnumerateFiles(root, "manifest.json", SearchOption.AllDirectories))
            {
                token.ThrowIfCancellationRequested();
                if (owner != user() || origin != api.Origin) return;
                try
                {
                    if (new FileInfo(path).Length > 2 * 1024 * 1024) continue;
                    var manifest = JsonSerializer.Deserialize<Manifest>(await File.ReadAllTextAsync(path, token), Json);
                    if (manifest is null || manifest.Outcome != "MapComplete" || manifest.State.RunId != manifest.RunId) continue;
                    var manifestBytes = await File.ReadAllBytesAsync(path, token);
                    var manifestEntry = new Entry("manifest.json", manifestBytes.LongLength, Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant());
                    if (manifest.Artifacts is null || manifest.Artifacts.Length is < 1 or > 256 ||
                        manifest.Artifacts.Any(x => x is null || string.IsNullOrWhiteSpace(x.File) || string.IsNullOrWhiteSpace(x.Sha256) || x.Bytes <= 0) ||
                        manifest.Artifacts.Select(x => x.File).Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Artifacts.Length ||
                        manifest.Artifacts.Any(x => x.File.Equals("manifest.json", StringComparison.OrdinalIgnoreCase)))
                        throw new IOException("Manifest contains invalid or duplicate entries.");
                    if (manifest.Artifacts.Count(x => x.File == $"corleon_{manifest.RunId}_{manifest.State.MapIndex}.dem") != 1)
                        throw new IOException("Manifest must contain exactly one official demo.");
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
                        if (File.Exists(receiptPath)) continue;
                        await using var verify = File.OpenRead(file);
                        if (verify.Length != entry.Bytes || !string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(verify, token)), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            throw new IOException("Preserved evidence no longer matches its manifest.");
                        verify.Position = 0;
                        if (owner != user() || origin != api.Origin) return;
                        log.Info($"Uploading {entry.File} for map {manifest.State.MapIndex + 1} ({entry.Bytes:N0} bytes).");
                        var receipt = await api.UploadDemoAsync(manifest.RunId, manifest.State.MapIndex, entry.Sha256, entry.Bytes, verify, token, isDemo ? null : entry.File);
                        if (owner != user() || origin != api.Origin) return;
                        Directory.CreateDirectory(receiptFolder);
                        var temp = receiptPath + ".tmp";
                        await File.WriteAllTextAsync(temp, receipt, token);
                        File.Move(temp, receiptPath, true);
                        log.Success($"{entry.File} upload confirmed for map {manifest.State.MapIndex + 1}.");
                    }
                }
                catch (HttpRequestException e) when (e.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
                { log.Warning("Demo upload deferred: " + e.StatusCode); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
                { log.Warning("Demo upload deferred: " + e.Message); }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException or InvalidOperationException)
        { log.Warning("Demo upload queue will retry: " + e.Message); }
        finally { _gate.Release(); }
    }
}
