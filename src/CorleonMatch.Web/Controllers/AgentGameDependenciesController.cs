using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CorleonMatch.Web.Controllers;

public sealed record GameDependency(string Name, string Version, string Sha256, long Size, string DownloadUrl);
public sealed record GameDependencyManifest(int Revision, IReadOnlyList<GameDependency> Plugins, IReadOnlyList<GameDependency> Frameworks);

[ApiController]
[Authorize]
[Route("api/agent/game-dependencies/counter-strike-source")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AgentGameDependenciesController(IWebHostEnvironment environment) : ControllerBase
{
    private const string RoutePrefix = "/api/agent/game-dependencies/counter-strike-source/";
    private string Root => Path.Combine(environment.WebRootPath, "game-dependencies", "counter-strike-source");
    private sealed record Catalog(int Revision, Entry[] Plugins, Entry[] Frameworks);
    private sealed record Entry(string Name, string Version, string Sha256);

    private async Task<Catalog> ReadCatalog(CancellationToken token)
    {
        await using var stream = System.IO.File.OpenRead(Path.Combine(Root, "manifest.json"));
        var catalog = await JsonSerializer.DeserializeAsync<Catalog>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web), token)
            ?? throw new InvalidOperationException("Dependency manifest missing.");
        if (catalog.Revision < 1 || catalog.Plugins.Length is < 1 or > 32 ||
            catalog.Plugins.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != catalog.Plugins.Length ||
            !catalog.Frameworks.Select(p => p.Name).SequenceEqual(new[] { "metamod", "sourcemod" }) ||
            catalog.Plugins.Any(p => !ValidPluginName(p.Name)) ||
            catalog.Plugins.Concat(catalog.Frameworks).Any(p => p.Sha256.Length != 64 || !p.Sha256.All(Uri.IsHexDigit)))
            throw new InvalidOperationException("Invalid dependency manifest.");
        return catalog;
    }

    private static bool ValidPluginName(string name) => name.Length is > 8 and <= 80 &&
        name.StartsWith("corleon_", StringComparison.Ordinal) && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');

    private async Task<GameDependency[]> Describe(Entry[] entries, string folder, string extension, long limit, CancellationToken token)
    {
        var result = new List<GameDependency>();
        foreach (var item in entries)
        {
            await using var stream = System.IO.File.OpenRead(Path.Combine(Root, folder, item.Name + extension));
            if (stream.Length < 1 || stream.Length > limit ||
                !Convert.ToHexString(await SHA256.HashDataAsync(stream, token)).Equals(item.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Dependency artifact does not match manifest.");
            result.Add(new(item.Name, item.Version, item.Sha256, stream.Length, RoutePrefix + folder + "/" + item.Name));
        }
        return result.ToArray();
    }

    [HttpGet(Name = "GetAgentGameDependencies")]
    [ProducesResponseType<GameDependencyManifest>(200)]
    public async Task<ActionResult<GameDependencyManifest>> Manifest(CancellationToken token)
    {
        var catalog = await ReadCatalog(token);
        return new GameDependencyManifest(catalog.Revision,
            await Describe(catalog.Plugins, "plugins", ".smx", 8 * 1024 * 1024, token),
            await Describe(catalog.Frameworks, "frameworks", ".zip", 128 * 1024 * 1024, token));
    }

    [HttpGet("plugins/{name}", Name = "DownloadAgentGamePlugin")]
    [ProducesResponseType(typeof(FileResult), 200, "application/octet-stream")]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Download(string name, CancellationToken token)
    {
        if (!ValidPluginName(name)) return NotFound();
        var catalog = await ReadCatalog(token);
        if (!catalog.Plugins.Any(p => p.Name == name)) return NotFound();
        return PhysicalFile(Path.Combine(Root, "plugins", name + ".smx"), "application/octet-stream", name + ".smx");
    }

    [HttpGet("frameworks/{name}", Name = "DownloadAgentGameFramework")]
    [ProducesResponseType(typeof(FileResult), 200, "application/octet-stream")]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DownloadFramework(string name, CancellationToken token)
    {
        if (name is not ("metamod" or "sourcemod")) return NotFound();
        var catalog = await ReadCatalog(token);
        if (!catalog.Frameworks.Any(p => p.Name == name)) return NotFound();
        return PhysicalFile(Path.Combine(Root, "frameworks", name + ".zip"), "application/octet-stream", name + ".zip");
    }
}
