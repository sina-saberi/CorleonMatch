using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using CorleonMatch.GameServers.CounterStrikeSource;

namespace CorleonMatch.Agent.Services;

internal sealed record GameDependency(string Name, string Version, string Sha256, long Size, string DownloadUrl);
internal sealed record GameDependencyManifest(int Revision, IReadOnlyList<GameDependency> Plugins, IReadOnlyList<GameDependency> Frameworks);

internal sealed class GameDependencyInstaller(AuthenticationClient api, AgentLog log)
{
    internal static void EnsureServerStopped()
    {
        foreach (var name in new[] { "srcds", "srcds_win64", "hl2", "hl2_win64", "cstrike", "cstrike_win64", "Counter-Strike_Source" })
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                if (processes.Length != 0)
                    throw new InvalidOperationException("Close running game and dedicated server processes before preparing the server.");
            }
            finally { foreach (var process in processes) process.Dispose(); }
        }
    }

    internal async Task SynchronizeAsync(string gamePath, CancellationToken token)
    {
        var root = CounterStrikeSourceInstallation.Normalize(gamePath);
        if (root is null || !CounterStrikeSourceInstallation.IsValid(root))
            throw new InvalidOperationException("Invalid game installation.");
        EnsureServerStopped();
        var plugins = Path.Combine(root, "cstrike", "addons", "sourcemod", "plugins");
        FrameworkArchive.RejectReparsePoints(plugins);
        var catalog = await api.GetGameDependenciesAsync(token);
        if (catalog.Revision < 2 || catalog.Plugins is null || catalog.Plugins.Count is < 1 or > 32 ||
            catalog.Plugins.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != catalog.Plugins.Count ||
            !catalog.Plugins.Any(p => p.Name == "corleon_roster"))
            throw new InvalidOperationException("Invalid required plugin catalog.");
        foreach (var item in catalog.Plugins)
        {
            if (string.IsNullOrEmpty(item.Name) || item.Name.Length is <= 8 or > 80 || !item.Name.StartsWith("corleon_", StringComparison.Ordinal) ||
                !item.Name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') ||
                item.Size is < 1 or > 8 * 1024 * 1024 || item.Sha256 is not { Length: 64 } || !item.Sha256.All(Uri.IsHexDigit) ||
                item.DownloadUrl != "/api/agent/game-dependencies/counter-strike-source/plugins/" + item.Name)
                throw new InvalidOperationException("Invalid plugin entry.");
        }
        if (catalog.Frameworks is null ||
            !catalog.Frameworks.Select(p => p.Name).SequenceEqual(new[] { "metamod", "sourcemod" }))
            throw new InvalidOperationException("Invalid framework catalog.");
        foreach (var item in catalog.Frameworks)
            if (item.Size is < 1 or > 128 * 1024 * 1024 || item.Sha256 is not { Length: 64 } || !item.Sha256.All(Uri.IsHexDigit) ||
                item.DownloadUrl != "/api/agent/game-dependencies/counter-strike-source/frameworks/" + item.Name)
                throw new InvalidOperationException("Invalid framework entry.");

        var cstrike = Path.Combine(root, "cstrike");
        var x64 = File.Exists(Path.Combine(root, "srcds_win64.exe")) &&
            File.Exists(Path.Combine(root, "bin", "x64", "engine.dll")) &&
            File.Exists(Path.Combine(cstrike, "bin", "x64", "server.dll"));
        foreach (var item in catalog.Frameworks)
        {
            if (FrameworkArchive.IsInstalled(cstrike, item.Name, x64))
            {
                log.Info(item.Name + " already installed; preserving existing version.");
                continue;
            }
            log.Info("Installing " + item.Name + " " + item.Version + ".");
            var bytes = await GetVerifiedPackageAsync(item, token);
            EnsureServerStopped();
            await FrameworkArchive.InstallMissingAsync(cstrike, item.Name, bytes, token);
            if (!FrameworkArchive.IsInstalled(cstrike, item.Name, x64))
                throw new InvalidOperationException("Framework installation incomplete or incompatible: " + item.Name);
            log.Success("Installed " + item.Name + ".");
        }
        foreach (var item in catalog.Plugins)
        {
            token.ThrowIfCancellationRequested();
            var target = Path.Combine(plugins, item.Name + ".smx");
            FrameworkArchive.RejectReparsePoints(target);
            if (File.Exists(target))
            {
                await using var installed = File.OpenRead(target);
                if (installed.Length == item.Size &&
                    Convert.ToHexString(await SHA256.HashDataAsync(installed, token)).Equals(item.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    log.Info(item.Name + " is up to date.");
                    continue;
                }
            }
            log.Info("Downloading " + item.Name + " " + item.Version + ".");
            var bytes = await GetVerifiedPackageAsync(item, token);
            var temporary = Path.Combine(plugins, ".corleon-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    await stream.WriteAsync(bytes, token);
                token.ThrowIfCancellationRequested();
                EnsureServerStopped();
                FrameworkArchive.RejectReparsePoints(target);
                File.Move(temporary, target, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            log.Success("Installed " + item.Name + ".");
        }
    }
    private async Task<byte[]> GetVerifiedPackageAsync(GameDependency item, CancellationToken token)
    {
        bool Verified(byte[] bytes) => bytes.LongLength == item.Size &&
            Convert.ToHexString(SHA256.HashData(bytes)).Equals(item.Sha256, StringComparison.OrdinalIgnoreCase);
        var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch", "dependencies");
        FrameworkArchive.RejectReparsePoints(cache);
        Directory.CreateDirectory(cache);
        var path = Path.Combine(cache, item.Sha256.ToLowerInvariant());
        FrameworkArchive.RejectReparsePoints(path);
        if (File.Exists(path) && new FileInfo(path).Length == item.Size)
        {
            var cached = await File.ReadAllBytesAsync(path, token);
            if (Verified(cached)) return cached;
        }
        var bytes = await api.DownloadGameDependencyAsync(item, token);
        if (!Verified(bytes)) throw new InvalidOperationException("Dependency checksum mismatch.");
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await output.WriteAsync(bytes, token);
            FrameworkArchive.RejectReparsePoints(path);
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return bytes;
    }
}
