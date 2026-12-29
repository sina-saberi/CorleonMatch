using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace CorleonMatch.Agent.GameServer;

/// <summary>Repairs the bundled server runtime offline, under the installation's server lease.</summary>
internal static class ServerDependencyBundle
{
    internal const string ResourceName = "CorleonMatch.ServerDependencies.zip";
    internal const string BundleVersion = "cssdm-328-cm1-sm-7265-gamedata-7268-mm-1231";
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private sealed record Manifest(string Version, Entry[] Files);
    private sealed record Entry(string Path, string Sha256, bool PreserveExisting);

    internal static async Task EnsureAsync(string installation, string storage, Action<string> log, CancellationToken token)
    {
        await Gate.WaitAsync(token);
        try
        {
            var root = Path.GetFullPath(installation);
            RejectLinks(root);
            // Share the launcher's lease, and also exclude unrelated SRCDS processes.
            using var lease = new FileStream(Path.Combine(root, ".corleon-server.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
            if (lease.Length != 0) throw new InvalidOperationException("Server ownership must be reconciled before dependency provisioning.");
            foreach (var name in new[] { "srcds", "srcds_win64" })
                foreach (var process in Process.GetProcessesByName(name))
                    using (process)
                        if (!process.HasExited) throw new InvalidOperationException("Server dependency provisioning is deferred until the dedicated server stops.");

            using var resource = typeof(ServerDependencyBundle).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new IOException("The Agent is missing its bundled server dependencies. Install a complete Agent release.");
            using var archive = new ZipArchive(resource, ZipArchiveMode.Read);
            await ProvisionAsync(archive, Path.Combine(root, "cstrike"), storage, log, token);
        }
        catch (InvalidDataException error)
        {
            throw new IOException("Bundled server dependencies are invalid. Install a complete Agent release.", error);
        }
        catch (JsonException error)
        {
            throw new IOException("The Agent dependency manifest is invalid. Install a complete Agent release.", error);
        }
        catch (UnauthorizedAccessException error)
        {
            throw new UnauthorizedAccessException($"Windows denied access while preparing server dependencies in '{installation}'. " +
                "Approve administrator access when starting the Agent and close CS:S clients using this installation. " + error.Message, error);
        }
        finally { Gate.Release(); }
    }

    /// <summary>Applies only manifest-listed files; configurations are seeded only when absent.</summary>
    internal static async Task ProvisionAsync(ZipArchive archive, string gameRoot, string storage,
        Action<string> log, CancellationToken token)
    {
        await using var manifestStream = archive.GetEntry("manifest.json")?.Open()
            ?? throw new InvalidDataException("Dependency manifest missing.");
        var manifest = await JsonSerializer.DeserializeAsync<Manifest>(manifestStream, Json, token)
            ?? throw new InvalidDataException("Dependency manifest invalid.");
        if (manifest.Version != BundleVersion || manifest.Files is null || manifest.Files.Length is < 10 or > 4096 ||
            manifest.Files.Any(entry => entry is null || string.IsNullOrEmpty(entry.Path) || string.IsNullOrEmpty(entry.Sha256)) ||
            manifest.Files.Select(entry => entry.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Files.Length)
            throw new InvalidDataException("Dependency manifest has an unsupported version or duplicate files.");

        // Verify the whole payload before touching the installation. A partial write
        // remains repairable on retry; each individual replacement is atomic.
        foreach (var entry in manifest.Files)
        {
            _ = Target(gameRoot, entry.Path);
            var source = archive.GetEntry(entry.Path) ?? throw new InvalidDataException("Dependency payload missing.");
            await using var stream = source.Open();
            if (!string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(stream, token)), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Dependency payload hash mismatch: " + entry.Path);
        }
        var repaired = 0;
        foreach (var entry in manifest.Files)
        {
            token.ThrowIfCancellationRequested();
            var target = Target(gameRoot, entry.Path);
            try
            {
                RejectLinks(target);
                if (File.Exists(target) && (entry.PreserveExisting || await MatchesAsync(target, entry.Sha256, token))) continue;
                if (File.Exists(target)) await BackupAsync(target, storage, entry.Path, token);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    await using (var input = archive.GetEntry(entry.Path)!.Open())
                    await using (var output = File.Create(temporary)) await input.CopyToAsync(output, token);
                    File.Move(temporary, target, true);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
                repaired++;
            }
            catch (UnauthorizedAccessException error)
            {
                throw new UnauthorizedAccessException($"Cannot update server dependency '{target}'. " +
                    "Windows denied access; a running CS:S client may have this file loaded.", error);
            }
            catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33)
            {
                throw new IOException($"Server dependency '{target}' is in use. Close the CS:S client using this installation and retry.", error);
            }
        }

        // Migrate old auto-loaded CSS:DM copies out of SourceMod's recursive
        // plugin scan. Keep their exact bytes in backups; never touch other plugins.
        foreach (var plugin in new[] { "dm_basics", "dm_equipment", "dm_spawn_protection", "dm_preset_spawns", "dm_bot_quotas" })
            foreach (var relative in new[] { $"addons/sourcemod/plugins/cssdm/{plugin}.smx", $"addons/sourcemod/plugins/{plugin}.smx" })
            {
                var active = Target(gameRoot, relative);
                RejectLinks(active);
                if (!File.Exists(active)) continue;
                await BackupAsync(active, storage, relative, token);
                // Move rather than discard an existing plugin, including customized copies.
                var disabled = Target(gameRoot, $"addons/sourcemod/plugins/disabled/cssdm/legacy-{plugin}-{Guid.NewGuid():N}.smx");
                File.Move(active, disabled);
                repaired++;
            }
        foreach (var relative in new[] { "addons/sourcemod/extensions/cssdm.autoload", "addons/sourcemod/extensions/x64/cssdm.autoload" })
        {
            var active = Target(gameRoot, relative);
            RejectLinks(active);
            if (!File.Exists(active)) continue;
            var disabled = Target(gameRoot, relative + ".corleon-disabled-" + Guid.NewGuid().ToString("N"));
            File.Move(active, disabled);
            repaired++;
        }
        ValidateArchitecture(gameRoot, false);
        ValidateArchitecture(gameRoot, true);
        log(repaired == 0 ? "Bundled server dependencies verified; no repairs needed. CSS:DM is activated by the match host."
            : $"Provisioned/repaired {repaired} server dependency files ({manifest.Version}); host configurations preserved, CSS:DM disabled.");
    }

    private static string Target(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || relative.Contains('\\') || relative.Contains(':') ||
            relative.Split('/').Any(part => part is "" or "." or "..")) throw new InvalidDataException("Unsafe dependency path.");
        var prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(Path.Combine(prefix, relative));
        if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unsafe dependency path.");
        return target;
    }

    private static void RejectLinks(string path)
    {
        for (var item = path; item is not null; item = Path.GetDirectoryName(item))
            if ((File.Exists(item) || Directory.Exists(item)) && (File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Server dependency paths must not traverse symbolic links or junctions.");
    }

    private static async Task<bool> MatchesAsync(string path, string hash, CancellationToken token)
    {
        await using var stream = File.OpenRead(path);
        return string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(stream, token)), hash, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task BackupAsync(string path, string storage, string relative, CancellationToken token)
    {
        await using var source = File.OpenRead(path);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(source, token));
        var backup = Target(Path.Combine(storage, "dependency-backups", hash), relative);
        RejectLinks(backup);
        Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
        if (!File.Exists(backup)) File.Copy(path, backup);
    }

    /// <summary>Checks each native layer matches the server architecture before startup.</summary>
    private static void ValidateArchitecture(string root, bool x64)
    {
        var files = new[]
        {
            x64 ? "addons/metamod/bin/win64/server.dll" : "addons/metamod/bin/server.dll",
            x64 ? "addons/metamod/bin/win64/metamod.2.css.dll" : "addons/metamod/bin/metamod.2.css.dll",
            x64 ? "addons/sourcemod/bin/sourcemod_mm.x64.dll" : "addons/sourcemod/bin/sourcemod_mm.dll",
            $"addons/sourcemod/bin/{(x64 ? "x64/" : "")}sourcemod.2.css.dll",
            $"addons/sourcemod/extensions/{(x64 ? "x64/" : "")}cssdm.ext.2.css.dll",
            $"addons/sourcemod/extensions/{(x64 ? "x64/" : "")}game.cstrike.ext.2.css.dll",
            $"addons/sourcemod/extensions/{(x64 ? "x64/" : "")}sdkhooks.ext.2.css.dll",
            $"addons/sourcemod/extensions/{(x64 ? "x64/" : "")}sdktools.ext.2.css.dll",
        };
        foreach (var file in files)
        {
            using var stream = File.OpenRead(Target(root, file));
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt16() != 0x5a4d || stream.Length < 64) throw new InvalidDataException("Invalid server dependency: " + file);
            stream.Position = 0x3c;
            var offset = reader.ReadInt32();
            if (offset < 64 || offset > stream.Length - 6) throw new InvalidDataException("Invalid server dependency: " + file);
            stream.Position = offset;
            if (reader.ReadUInt32() != 0x4550 || reader.ReadUInt16() != (x64 ? 0x8664 : 0x14c))
                throw new InvalidDataException("Incompatible server dependency architecture: " + file);
        }
    }
}
