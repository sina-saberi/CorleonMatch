using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using CorleonMatch.Application.Agent.DemoUploads;
using CorleonMatch.Application.Matches.Replays;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Storage;

public sealed class MinioDemoStorage(IConfiguration config) : IDemoStorage, ITournamentReplayStorage
{
    private const string Bucket = "corleonmatch-demos";

    public async Task<TournamentReplayDownload?> OpenAsync(string key, CancellationToken token, ReplayByteRange? range = null)
    {
        var endpoint = config["Minio:Endpoint"] ?? throw new InvalidOperationException("Object storage is not configured.");
        var client = new AmazonS3Client(config["Minio:AccessKey"], config["Minio:SecretKey"],
            new AmazonS3Config { ServiceURL = endpoint, ForcePathStyle = true, AuthenticationRegion = "us-east-1" });
        try
        {
            var request = new GetObjectRequest { BucketName = Bucket, Key = key };
            if (range is not null) request.ByteRange = new ByteRange(range.Start, range.End);
            var response = await client.GetObjectAsync(request, token);
            return new(response.ResponseStream, new ReplayDownloadOwner(client, response));
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { client.Dispose(); return null; }
        catch { client.Dispose(); throw; }
    }

    private sealed class ReplayDownloadOwner(AmazonS3Client client, GetObjectResponse response) : IDisposable
    {
        public void Dispose() { response.Dispose(); client.Dispose(); }
    }

    public async Task<bool> VerifyAsync(string key, long bytes, string sha256, CancellationToken token)
    {
        var endpoint = config["Minio:Endpoint"] ?? throw new InvalidOperationException("Object storage is not configured.");
        using var client = new AmazonS3Client(config["Minio:AccessKey"], config["Minio:SecretKey"],
            new AmazonS3Config { ServiceURL = endpoint, ForcePathStyle = true, AuthenticationRegion = "us-east-1" });
        try
        {
            var metadata = await client.GetObjectMetadataAsync(Bucket, key, token);
            return metadata.Headers.ContentLength == bytes && metadata.Metadata["x-amz-meta-sha256"] == sha256;
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { return false; }
    }

    public async Task<bool> StoreAsync(string key, Stream content, long bytes, string sha256, CancellationToken token)
    {
        var endpoint = config["Minio:Endpoint"] ?? throw new InvalidOperationException("Object storage is not configured.");
        using var client = new AmazonS3Client(config["Minio:AccessKey"], config["Minio:SecretKey"],
            new AmazonS3Config { ServiceURL = endpoint, ForcePathStyle = true, AuthenticationRegion = "us-east-1" });
        try { await client.PutBucketAsync(new PutBucketRequest { BucketName = Bucket }, token); }
        catch (AmazonS3Exception e) when (e.ErrorCode == "BucketAlreadyOwnedByYou") { }

        async Task<bool> ExistsAsync()
        {
            try
            {
                var metadata = await client.GetObjectMetadataAsync(Bucket, key, token);
                if (metadata.Headers.ContentLength != bytes || metadata.Metadata["x-amz-meta-sha256"] != sha256)
                    throw new InvalidOperationException("Existing object metadata does not match the demo.");
                return true;
            }
            catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { return false; }
        }

        if (await ExistsAsync()) return true;
        var request = new PutObjectRequest
        {
            BucketName = Bucket, Key = key, InputStream = content, ContentType = "application/octet-stream",
            AutoCloseStream = false, IfNoneMatch = "*"
        };
        request.Metadata["sha256"] = sha256;
        try { await client.PutObjectAsync(request, token); }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.PreconditionFailed)
        {
            if (await ExistsAsync()) return true;
            throw;
        }
        if (!await ExistsAsync()) throw new IOException("Stored demo could not be verified.");
        return false;
    }
}
