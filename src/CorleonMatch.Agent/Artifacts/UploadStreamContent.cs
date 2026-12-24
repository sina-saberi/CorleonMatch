using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;

namespace CorleonMatch.Agent.Artifacts;

// Counts bytes written to the HTTP transport. Only the API receipt confirms an upload.
/// <summary>Streams artifact content for upload.</summary>
internal sealed class UploadStreamContent(Stream source, long length, Action<long> progress) : HttpContent
{
    protected override bool TryComputeLength(out long size) { size = length; return true; }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken token)
    {
        var buffer = new byte[81920];
        long sent = 0;
        var clock = Stopwatch.StartNew();
        int read;
        while ((read = await source.ReadAsync(buffer, token)) != 0)
        {
            await stream.WriteAsync(buffer.AsMemory(0, read), token);
            sent += read;
            if (clock.ElapsedMilliseconds >= 150)
            {
                progress(sent);
                clock.Restart();
            }
        }
        progress(sent);
    }
}
