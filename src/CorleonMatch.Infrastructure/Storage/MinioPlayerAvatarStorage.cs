using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using CorleonMatch.Application.Players.Interfaces;
using CorleonMatch.Application.Players.Models;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Storage;

public sealed class MinioPlayerAvatarStorage(IConfiguration config) : IPlayerAvatarStorage
{
    private const string Bucket = "corleonmatch-avatars";
    private AmazonS3Client CreateClient() => new(config["Minio:AccessKey"], config["Minio:SecretKey"],
        new AmazonS3Config { ServiceURL = config["Minio:Endpoint"] ?? throw new InvalidOperationException("Object storage is not configured."),
            ForcePathStyle = true, AuthenticationRegion = "us-east-1" });

    public async Task StoreAsync(string key, PlayerAvatarImage image, CancellationToken token)
    {
        using var client = CreateClient();
        try { await client.PutBucketAsync(new PutBucketRequest { BucketName = Bucket }, token); }
        catch (AmazonS3Exception e) when (e.ErrorCode == "BucketAlreadyOwnedByYou") { }
        using var stream = new MemoryStream(image.Content, writable: false);
        await client.PutObjectAsync(new PutObjectRequest { BucketName = Bucket, Key = key, InputStream = stream,
            ContentType = image.ContentType, AutoCloseStream = false, IfNoneMatch = "*" }, token);
    }

    public async Task<byte[]?> ReadAsync(string key, CancellationToken token)
    {
        using var client = CreateClient();
        try
        {
            using var response = await client.GetObjectAsync(Bucket, key, token);
            if (response.ContentLength is < 1 or > PlayerAvatarImage.MaxBytes) throw new IOException("Invalid stored profile picture size.");
            using var content = new MemoryStream();
            var buffer = new byte[81920];
            int read;
            while ((read = await response.ResponseStream.ReadAsync(buffer, token)) != 0)
            {
                if (content.Length + read > PlayerAvatarImage.MaxBytes) throw new IOException("Stored profile picture exceeds the limit.");
                await content.WriteAsync(buffer.AsMemory(0, read), token);
            }
            return content.ToArray();
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { return null; }
    }
}
