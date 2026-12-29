using CorleonMatch.Application.Matches.Replays;
using CorleonMatch.Infrastructure.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class ReplayByteRangeTests
{
    [Theory]
    [InlineData(0L, 3L, 10L, 0L, 3L)]
    [InlineData(4L, null, 10L, 4L, 9L)]
    [InlineData(4L, 99L, 10L, 4L, 9L)]
    [InlineData(null, 3L, 10L, 7L, 9L)]
    [InlineData(null, 99L, 10L, 0L, 9L)]
    public void ResolvesClosedOpenAndSuffixRanges(long? from, long? to, long length, long start, long end)
    {
        var range = new ReplayByteRangeRequest(from, to).Resolve(length);
        Assert.Equal(new(start, end), range);
        Assert.Equal(end - start + 1, range!.Length);
    }

    [Theory]
    [InlineData(-1L, 4L, 10L)]
    [InlineData(10L, null, 10L)]
    [InlineData(8L, 4L, 10L)]
    [InlineData(null, 0L, 10L)]
    [InlineData(null, null, 10L)]
    [InlineData(0L, 4L, 0L)]
    public void RejectsUnsatisfiableRanges(long? from, long? to, long length) =>
        Assert.Null(new ReplayByteRangeRequest(from, to).Resolve(length));

    [Fact]
    public async Task ObjectStorageReceivesTheRangeAndReturnsOnlyTheRequestedBytes()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        string? received = null;
        app.MapGet("/{**path}", async context =>
        {
            received = context.Request.Headers.Range;
            context.Response.StatusCode = 206;
            context.Response.Headers.ContentRange = "bytes 3-6/10";
            context.Response.ContentType = "application/octet-stream";
            context.Response.ContentLength = 4;
            await context.Response.Body.WriteAsync(new byte[] { 3, 4, 5, 6 });
        });
        await app.StartAsync();
        try
        {
            var configuration = new ConfigurationManager
            {
                ["Minio:Endpoint"] = app.Urls.Single(),
                ["Minio:AccessKey"] = "test-access",
                ["Minio:SecretKey"] = "test-secret"
            };
            using var download = await new MinioDemoStorage(configuration).OpenAsync("fixture.dem", default, new(3, 6));
            Assert.NotNull(download);
            using var bytes = new MemoryStream();
            await download.Content.CopyToAsync(bytes);
            Assert.Equal("bytes=3-6", received);
            Assert.Equal(new byte[] { 3, 4, 5, 6 }, bytes.ToArray());
        }
        finally { await app.StopAsync(); }
    }
}
