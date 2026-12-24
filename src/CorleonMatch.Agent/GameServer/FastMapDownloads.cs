using System.IO;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CorleonMatch.Agent.GameServer;

// LAN-only HTTP endpoint for the exact map files selected for this owned tournament.
// The game requests these files directly, including clients without an Agent.
/// <summary>Manages fast map download support.</summary>
public sealed class FastMapDownloads : IAsyncDisposable
{
    private readonly WebApplication _app;
    public string BaseUrl { get; }
    private FastMapDownloads(WebApplication app, string baseUrl)
    { _app = app; BaseUrl = baseUrl; }

    public static async Task<FastMapDownloads?> StartAsync(string installation, IEnumerable<string> maps,
        IPAddress address, CancellationToken token)
    {
        var directory = Path.Combine(installation, "cstrike", "maps");
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var map in maps)
        {
            if (string.IsNullOrEmpty(map) || !map.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
                throw new InvalidOperationException("Invalid tournament map name.");
            foreach (var extension in new[] { ".bsp", ".res", ".nav", ".txt" })
            {
                var name = map + extension;
                var path = Path.Combine(directory, name);
                if (File.Exists(path) && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                    files[name] = path;
            }
        }
        if (!files.Any(file => file.Key.EndsWith(".bsp", StringComparison.OrdinalIgnoreCase) &&
            new FileInfo(file.Value).Length > 64L * 1024 * 1024)) return null;

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(address, 0));
        var app = builder.Build();
        app.MapMethods("/maps/{file}", ["GET", "HEAD"], (string file) =>
            files.TryGetValue(file, out var path) && File.Exists(path) && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)
                ? Results.File(path, "application/octet-stream", enableRangeProcessing: true)
                : Results.NotFound());
        try
        {
            await app.StartAsync(token);
            var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            return new(app, url.TrimEnd('/') + "/");
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
    }
}
