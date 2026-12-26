using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace CorleonMatch.Agent.GameServer;

internal static class DeathmatchEquipment
{
    private static readonly string[] Secondary = ["glock", "usp", "p228", "deagle", "elite", "fiveseven"];
    private static readonly string[] Primary =
    [
        "ak47", "m4a1", "galil", "famas", "aug", "sg552", "awp", "scout", "g3sg1", "sg550",
        "mac10", "tmp", "mp5navy", "ump45", "p90", "m3", "xm1014", "m249"
    ];

    // CSS:DM reads map overrides during OnConfigsExecuted. Preserve host-supplied overrides.
    internal static async Task<string?> WriteMenuAsync(string installation, string map,
        IReadOnlyList<string> restricted, CancellationToken token)
    {
        if (restricted.Count == 0) return null;
        if (!Regex.IsMatch(map, @"\A[A-Za-z0-9_-]{1,128}\z")) throw new ArgumentException("Invalid map.", nameof(map));
        var directory = Directory.CreateDirectory(Path.Combine(installation, "cstrike", "cfg", "cssdm", "maps"));
        var path = Path.Combine(directory.FullName, map + ".equip.txt");
        if (File.Exists(path)) return null;

        var primary = Primary.Except(restricted).ToArray();
        var secondary = Secondary.Except(restricted).ToArray();
        var config = new StringBuilder("\"Equipment\"\n{\n");
        void Section(string name, IEnumerable<string> items)
        {
            config.AppendLine($"\"{name}\"\n{{");
            foreach (var item in items) config.AppendLine($"\"weapon\" \"{item}\"");
            config.AppendLine("}");
        }
        Section("PrimaryMenu", primary);
        Section("SecondaryMenu", secondary);
        Section("BotItems", primary.Concat(secondary));
        config.AppendLine("}");

        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await stream.WriteAsync(Encoding.ASCII.GetBytes(config.ToString()), token);
            return path;
        }
        catch
        {
            await stream.DisposeAsync();
            File.Delete(path);
            throw;
        }
    }
}
