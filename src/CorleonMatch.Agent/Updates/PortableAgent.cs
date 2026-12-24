using System.IO;
using System.Reflection;

namespace CorleonMatch.Agent.Updates;

/// <summary>Provides portable Agent deployment information.</summary>
internal static class PortableAgent
{
    private static readonly Assembly Assembly = typeof(PortableAgent).Assembly;
    private static string? Metadata(string key) => Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(attribute => attribute.Key == key)?.Value;

    public static bool IsPortable => Metadata("PortableAgent") == "true";
    public static Version Version => Assembly.GetName().Version!;
    private static readonly string EndpointPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch", "backend-url.txt");

    public static string? ConfiguredEndpoint => Environment.GetEnvironmentVariable("CORLEONMATCH_API_URL") ??
        (string.IsNullOrWhiteSpace(Metadata("AgentApiUrl")) ? ReadEndpoint() : Metadata("AgentApiUrl"));

    private static string? ReadEndpoint()
    {
        if (!IsPortable || !File.Exists(EndpointPath)) return null;
        try
        {
            if (new FileInfo(EndpointPath).Length > 4096) return null;
            var value = File.ReadAllText(EndpointPath).Trim();
            return IsValidEndpoint(value) ? value : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public static bool IsValidEndpoint(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) &&
        string.IsNullOrEmpty(uri.UserInfo) && uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

    public static void SaveEndpoint(string value)
    {
        if (!IsValidEndpoint(value)) throw new ArgumentException("Invalid server address.");
        Directory.CreateDirectory(Path.GetDirectoryName(EndpointPath)!);
        var temporary = EndpointPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, value);
            File.Move(temporary, EndpointPath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public static async Task CopyResourceAsync(string name, string target, CancellationToken token)
    {
        await using var source = Assembly.GetManifestResourceStream(name) ?? throw new IOException("Missing bundled server plugin.");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var output = File.Create(temporary)) await source.CopyToAsync(output, token);
            File.Move(temporary, target, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
