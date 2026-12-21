using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using CorleonMatch.Application.Agent.Releases;
using CorleonMatch.Realtime.Contracts.Models;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Storage;

public sealed class MinioAgentReleaseStorage(IConfiguration config) : IAgentReleaseStorage
{
    private string Bucket => config["Minio:AgentReleasesBucket"] ?? "corleonmatch-agent-releases";
    private const string Key = "latest.exe";

    private AmazonS3Client CreateClient() => new(config["Minio:AccessKey"], config["Minio:SecretKey"],
        new AmazonS3Config { ServiceURL = config["Minio:Endpoint"] ?? throw new InvalidOperationException("Object storage is not configured."),
            ForcePathStyle = true, AuthenticationRegion = "us-east-1" });

    private async Task<GetObjectMetadataResponse?> MetadataAsync(AmazonS3Client client, CancellationToken token)
    {
        try { return await client.GetObjectMetadataAsync(Bucket, Key, token); }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { return null; }
    }

    private static AgentRelease Describe(GetObjectMetadataResponse metadata) =>
        new(metadata.Metadata["x-amz-meta-version"], metadata.Headers.ContentLength, metadata.Metadata["x-amz-meta-sha256"]);

    public async Task<AgentRelease?> GetLatestAsync(CancellationToken token)
    {
        using var client = CreateClient();
        var metadata = await MetadataAsync(client, token);
        return metadata is null ? null : Describe(metadata);
    }

    public async Task<AgentRelease> PublishAsync(string version, Stream content, long length, string sha256, CancellationToken token)
    {
        using var client = CreateClient();
        try { await client.PutBucketAsync(new PutBucketRequest { BucketName = Bucket }, token); }
        catch (AmazonS3Exception e) when (e.ErrorCode == "BucketAlreadyOwnedByYou") { }
        var current = await MetadataAsync(client, token);
        if (current is not null && Version.Parse(version) <= Version.Parse(Describe(current).Version))
            throw new AgentReleaseConflictException("Release version must increase.");
        var request = new PutObjectRequest { BucketName = Bucket, Key = Key, InputStream = content,
            ContentType = "application/octet-stream", AutoCloseStream = false };
        if (current is null) request.IfNoneMatch = "*";
        else request.IfMatch = current.ETag;
        request.Metadata["version"] = version;
        request.Metadata["sha256"] = sha256;
        try { await client.PutObjectAsync(request, token); }
        catch (AmazonS3Exception e) when (e.StatusCode is HttpStatusCode.PreconditionFailed or HttpStatusCode.Conflict)
        { throw new AgentReleaseConflictException("Another release was published concurrently.", e); }
        return new(version, length, sha256);
    }

    public async Task<AgentReleaseDownload?> OpenAsync(CancellationToken token)
    {
        var client = CreateClient();
        try
        {
            var response = await client.GetObjectAsync(Bucket, Key, token);
            return new(response.ResponseStream, new DownloadOwner(client, response));
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { client.Dispose(); return null; }
        catch { client.Dispose(); throw; }
    }

    private sealed class DownloadOwner(AmazonS3Client client, GetObjectResponse response) : IDisposable
    {
        public void Dispose() { response.Dispose(); client.Dispose(); }
    }
}
