using System.IO.Compression;
using System.Text.Json;
using CorleonMatch.Agent.GameServer;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class ServerDependencyBundleTests
{
    [Fact]
    public async Task OfflineBundleProvisionsRepairsAndPreservesConfigurationAndUnrelatedPlugins()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var game = Path.Combine(root.FullName, "cstrike");
            var storage = Path.Combine(root.FullName, "data");
            Directory.CreateDirectory(Path.Combine(game, "cfg", "cssdm"));
            var configuration = Path.Combine(game, "cfg", "cssdm", "cssdm.cfg");
            await File.WriteAllTextAsync(configuration, "// custom host configuration");
            var plugins = Directory.CreateDirectory(Path.Combine(game, "addons", "sourcemod", "plugins")).FullName;
            var custom = Path.Combine(plugins, "unrelated.smx");
            await File.WriteAllTextAsync(custom, "unrelated plugin");
            var legacy = Path.Combine(plugins, "cssdm", "dm_basics.smx");
            Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
            await File.WriteAllTextAsync(legacy, "legacy host plugin");
            using var resource = typeof(ServerDependencyBundleTests).Assembly.GetManifestResourceStream(ServerDependencyBundle.ResourceName)!;
            using var bundle = new ZipArchive(resource, ZipArchiveMode.Read);
            var messages = new List<string>();
            await ServerDependencyBundle.ProvisionAsync(bundle, game, storage, messages.Add, default);
            var core = Path.Combine(game, "addons", "sourcemod", "extensions", "x64", "cssdm.ext.2.css.dll");
            var original = await File.ReadAllBytesAsync(core);
            Assert.NotEmpty(original);
            Assert.False(File.Exists(legacy));
            Assert.Single(Directory.GetFiles(Path.Combine(plugins, "disabled", "cssdm"), "legacy-dm_basics-*.smx"));
            Assert.True(File.Exists(Path.Combine(plugins, "disabled", "cssdm", "dm_equipment.smx")));
            Assert.True(File.Exists(Path.Combine(game, "addons", "corleon-dependencies", "sources.zip")));
            await File.WriteAllTextAsync(core, "damaged managed binary");
            var missing = Path.Combine(plugins, "disabled", "cssdm", "dm_basics.smx");
            File.Delete(missing);
            await ServerDependencyBundle.ProvisionAsync(bundle, game, storage, messages.Add, default);
            Assert.Equal(original, await File.ReadAllBytesAsync(core));
            Assert.True(File.Exists(missing));
            Assert.Contains(Directory.GetFiles(Path.Combine(storage, "dependency-backups"), "*.dll", SearchOption.AllDirectories),
                path => File.ReadAllText(path) == "damaged managed binary");
            var timestamp = File.GetLastWriteTimeUtc(core);
            await ServerDependencyBundle.ProvisionAsync(bundle, game, storage, messages.Add, default);
            Assert.Equal(timestamp, File.GetLastWriteTimeUtc(core));
            Assert.Contains("no repairs needed", messages.Last());
            Assert.Equal("// custom host configuration", await File.ReadAllTextAsync(configuration));
            Assert.Equal("unrelated plugin", await File.ReadAllTextAsync(custom));

            // A loaded game DLL can deny replacement even with administrator rights.
            // Preserve it and report the exact dependency rather than a generic denial.
            await File.WriteAllTextAsync(core, "locked managed binary");
            using (var locked = new FileStream(core, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var failure = await Record.ExceptionAsync(() => ServerDependencyBundle.ProvisionAsync(bundle,
                    game, storage, messages.Add, default));
                Assert.NotNull(failure);
                Assert.True(failure is IOException or UnauthorizedAccessException);
                Assert.Contains(core, failure.Message);
            }
            Assert.Equal("locked managed binary", await File.ReadAllTextAsync(core));
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData("../outside.dll", "00")]
    [InlineData("addons/test.dll", "00")]
    public async Task InvalidPayloadIsRejectedBeforeWritingAnyFiles(string path, string hash)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            using var memory = new MemoryStream();
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
            {
                var files = Enumerable.Range(0, 10).Select(index => new { Path = index == 0 ? path : $"addons/test{index}.dll", Sha256 = hash, PreserveExisting = false });
                using (var writer = new StreamWriter(zip.CreateEntry("manifest.json").Open()))
                    writer.Write(JsonSerializer.Serialize(new { Version = "cssdm-328-sm-7265-gamedata-7268-mm-1231", Files = files }));
                using (var writer = new StreamWriter(zip.CreateEntry(path).Open())) writer.Write("invalid payload");
            }
            memory.Position = 0;
            using var bundle = new ZipArchive(memory, ZipArchiveMode.Read);
            await Assert.ThrowsAsync<InvalidDataException>(() => ServerDependencyBundle.ProvisionAsync(bundle,
                Path.Combine(root.FullName, "game"), Path.Combine(root.FullName, "data"), _ => { }, default));
            Assert.Empty(root.EnumerateFileSystemInfos());
        }
        finally { root.Delete(true); }
    }
}
