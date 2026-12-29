using CorleonMatch.Application.Matches.Replays;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace CorleonMatch.Infrastructure.Storage;

public sealed class LocalReplayAssetStorage(IConfiguration configuration, IHostEnvironment environment) : IReplayAssetStorage
{
    public ReplayAsset? Open(string name)
    {
        // The application handler restricts names; enforce a filename boundary here as well.
        if (name.Length is < 1 or > 128 || name.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('_' or '-')))
            return null;
        var configured = configuration["ReplayAssets:Directory"];
        var root = string.IsNullOrWhiteSpace(configured)
            ? environment.IsDevelopment() ? Path.Combine(environment.ContentRootPath, "ClientApp", ".local", "replay-assets")
                : Path.Combine(environment.ContentRootPath, "ReplayAssets")
            : Path.GetFullPath(configured, environment.ContentRootPath);
        FileStream stream;
        try
        {
            stream = new FileStream(Path.Combine(root, name + ".glb"), FileMode.Open, FileAccess.Read,
                FileShare.Read, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }

        try
        {
            // Read metadata from the same open file, even if a deployment replaces the path.
            var modified = File.GetLastWriteTimeUtc(stream.SafeFileHandle);
            return new ReplayAsset(stream, $"{modified.Ticks:x}-{stream.Length:x}");
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
