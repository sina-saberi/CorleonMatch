using System.IO.Compression;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Amazon.S3;
using Amazon.S3.Model;
using CorleonMatch.Application.Settings.Monitoring;
using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Matches.Enums;
using CorleonMatch.Infrastructure.Authentication;
using CorleonMatch.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CorleonMatch.Infrastructure.Monitoring;

public sealed partial class MonitoringStorage(IConfiguration config, LocalReplayAssetStorage assets, IServiceScopeFactory scopes,
    MonitoringDatabase database, ILogger<MonitoringStorage> logger) : IMonitoringStorage
{
    private const int PageSize = 25;
    private const string DemoBucket = "corleonmatch-demos";
    internal const string Demos = "demos", Evidence = "evidence", Uploaded = "uploaded", Other = "other";
    private readonly SemaphoreSlim backupGate = new(1, 1);

    private string[] Buckets => [DemoBucket, "corleonmatch-avatars", config["Minio:AgentReleasesBucket"] ?? "corleonmatch-agent-releases"];

    public async Task<StorageUsage> GetUsageAsync(CancellationToken token)
    {
        Dictionary<string, StorageCategory> totals = new()
        {
            [Demos] = new(Demos, 0, 0), [Evidence] = new(Evidence, 0, 0), [Uploaded] = new(Uploaded, 0, 0),
            [Other] = new(Other, 0, 0),
        };
        void Count(string category, long bytes)
        {
            var total = totals[category];
            totals[category] = total with { Bytes = total.Bytes + bytes, Count = total.Count + 1 };
        }

        foreach (var file in assets.MonitoringFiles()) Count(Uploaded, file.Bytes);
        var available = true;
        try
        {
            using var client = CreateClient();
            foreach (var bucket in Buckets.Distinct())
                await foreach (var item in ObjectsAsync(client, bucket, null, token))
                    Count(Category(bucket, item.Key), item.Size ?? 0);
        }
        catch (Exception exception) when (exception is AmazonS3Exception or HttpRequestException or InvalidOperationException)
        {
            logger.LogWarning("Monitoring could not read object storage ({ErrorType}).", exception.GetType().Name);
            available = false;
        }
        return new(totals.Values.ToArray(), available, await database.GetSizeAsync(token));
    }

    public async Task<StorageFiles> GetFilesAsync(GetStorageFiles query, CancellationToken token)
    {
        if (query.After?.Length > 1024) throw new ArgumentException("Invalid cursor.");
        List<StorageFile> files;
        if (query.Category == Uploaded)
        {
            files = assets.MonitoringFiles()
                .Where(file => string.CompareOrdinal(file.Key, query.After) > 0)
                .OrderBy(file => file.Key, StringComparer.Ordinal).Take(PageSize + 1).ToList();
        }
        else if (query.Category is Demos or Evidence)
        {
            files = [];
            using var client = CreateClient();
            await foreach (var item in ObjectsAsync(client, DemoBucket, query.After, token, "tournaments/"))
            {
                if (Category(DemoBucket, item.Key) != query.Category || item.ETag is null) continue;
                files.Add(new(item.Key, item.Size ?? 0, item.ETag));
                if (files.Count > PageSize) break;
            }
        }
        else throw new ArgumentException("Invalid category.");

        return new(files.Take(PageSize).ToArray(), files.Count > PageSize ? files[PageSize - 1].Key : null);
    }

    public async Task RemoveAsync(RemoveStorageFile command, CancellationToken token)
    {
        if (string.IsNullOrEmpty(command.Version) || command.Version.Length > 128 ||
            !await backupGate.WaitAsync(0, token))
            throw new InvalidOperationException("Storage is busy or the file version is invalid.");
        try
        {
            if (command.Category == Uploaded)
            {
                await assets.RemoveUploadAsync(command.Key, command.Version, token);
                return;
            }
            if (command.Category is not (Demos or Evidence) || Category(DemoBucket, command.Key) != command.Category)
                throw new ArgumentException("This file is not managed by the cleanup tool.");

            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var references = await db.Set<MatchArtifact>().Where(artifact => artifact.ObjectKey == command.Key).ToListAsync(token);
            var captures = references.Select(artifact => artifact.MatchCaptureId).Distinct().ToArray();
            if (captures.Length > 0 && await db.Set<MatchAnalysisRevision>().AnyAsync(revision =>
                captures.Contains(revision.MatchCaptureId) && revision.Status == AnalysisStatus.Processing, token))
                throw new InvalidOperationException("The file is in use by match analysis.");

            var requiredCaptures = references.Where(artifact => artifact.Role is MatchArtifactRole.Demo or MatchArtifactRole.Manifest)
                .Select(artifact => artifact.MatchCaptureId).Distinct().ToArray();
            if (requiredCaptures.Length > 0)
            {
                var pending = await db.Set<MatchAnalysisRevision>().Where(revision =>
                    requiredCaptures.Contains(revision.MatchCaptureId) && revision.Status == AnalysisStatus.Pending).ToListAsync(token);
                var now = DateTime.UtcNow;
                foreach (var revision in pending) revision.DiscardMissingInput(now);
            }
            db.RemoveRange(references);
            try { await db.SaveChangesAsync(token); }
            catch (DbUpdateConcurrencyException error) { throw new InvalidOperationException("The file is in use by match analysis.", error); }

            using var client = CreateClient();
            try
            {
                var current = await client.GetObjectMetadataAsync(DemoBucket, command.Key, token);
                // Older S3-compatible servers may ignore conditional DELETE headers.
                // These capture keys are content-addressed and existing keys are never overwritten.
                if (!string.Equals(current.ETag, command.Version, StringComparison.Ordinal))
                    throw new InvalidOperationException("The file has changed.");
                await client.DeleteObjectAsync(new DeleteObjectRequest
                    { BucketName = DemoBucket, Key = command.Key, IfMatch = command.Version }, token);
            }
            catch (AmazonS3Exception error) when (error.StatusCode is HttpStatusCode.PreconditionFailed or HttpStatusCode.Conflict)
            {
                throw new InvalidOperationException("The file has changed.", error);
            }
            catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound) { }
            // Once storage deletion succeeds, finish removing replay references even if the request disconnects.
            await transaction.CommitAsync(CancellationToken.None);
        }
        finally { backupGate.Release(); }
    }

    internal async Task WriteBackupAsync(string workingZip, string dump, CancellationToken token)
    {
        await backupGate.WaitAsync(token);
        try
        {
            var dumpName = await database.DumpAsync(dump, token);
            await using var target = new FileStream(workingZip, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, true);
            await using var archive = new ZipArchive(target, ZipArchiveMode.Create);
            await using (var input = File.OpenRead(dump))
                await AddAsync(archive, "database/" + dumpName, input, token);

            using var client = CreateClient();
            foreach (var bucket in Buckets.Distinct())
            {
                await foreach (var item in ObjectsAsync(client, bucket, null, token))
                {
                    if (item.Key.Split('/').Any(part => part is "." or ".." or "" || part.Contains('\\') || part.Contains(':')))
                        throw new IOException("An object key cannot be represented safely in the archive.");
                    using var response = await client.GetObjectAsync(new GetObjectRequest
                        { BucketName = bucket, Key = item.Key, EtagToMatch = item.ETag }, token);
                    var path = bucket + "/" + item.Key;
                    await AddAsync(archive, "objects/" + path, response.ResponseStream, token);
                    var metadata = response.Metadata.Keys.ToDictionary(key => key, key => response.Metadata[key]);
                    await using var manifest = await archive.CreateEntry("object-metadata/" + path + ".json", CompressionLevel.Fastest).OpenAsync(token);
                    await JsonSerializer.SerializeAsync(manifest, new { ContentType = response.Headers.ContentType, Metadata = metadata }, cancellationToken: token);
                }
            }

            foreach (var file in assets.MonitoringFiles())
            {
                await using var input = assets.OpenForBackup(file.Key) ?? throw new IOException("A replay asset changed during backup.");
                await AddAsync(archive, "replay-assets/uploaded/" + file.Key, input, token);
            }
        }
        finally { backupGate.Release(); }
    }

    private AmazonS3Client CreateClient() => new(config["Minio:AccessKey"], config["Minio:SecretKey"],
        new AmazonS3Config { ServiceURL = config["Minio:Endpoint"] ?? throw new InvalidOperationException("Object storage is not configured."),
            ForcePathStyle = true, AuthenticationRegion = "us-east-1" });

    private static async IAsyncEnumerable<S3Object> ObjectsAsync(AmazonS3Client client, string bucket, string? after,
        [EnumeratorCancellation] CancellationToken token, string? prefix = null)
    {
        var request = new ListObjectsV2Request { BucketName = bucket, StartAfter = after, Prefix = prefix };
        do
        {
            ListObjectsV2Response response;
            try { response = await client.ListObjectsV2Async(request, token); }
            catch (AmazonS3Exception error) when (error.ErrorCode == "NoSuchBucket") { yield break; }
            foreach (var item in response.S3Objects ?? []) yield return item;
            request.ContinuationToken = response.NextContinuationToken;
            request.StartAfter = null;
        } while (request.ContinuationToken is not null);
    }

    private static async Task AddAsync(ZipArchive archive, string name, Stream input, CancellationToken token)
    {
        await using var output = await archive.CreateEntry(name, CompressionLevel.Fastest).OpenAsync(token);
        await input.CopyToAsync(output, token);
    }

    private static string Category(string bucket, string key) =>
        bucket != DemoBucket ? Other : DemoKey().IsMatch(key) ? Demos : EvidenceKey().IsMatch(key) ? Evidence : Other;

    [GeneratedRegex(@"\Atournaments/[a-f0-9]{32}/runs/[a-f0-9]{32}/maps/[0-9]+/[a-f0-9]{64}\.dem\z")]
    private static partial Regex DemoKey();

    [GeneratedRegex(@"\Atournaments/[a-f0-9]{32}/runs/[a-f0-9]{32}/maps/[0-9]+/evidence/[a-f0-9]{64}/(?:manifest\.json|console\.log|[lL][0-9]{7}\.log)\z")]
    private static partial Regex EvidenceKey();
}
