using CorleonMatch.Agent.GameClient;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class GameIdentityLogReaderTests
{
    [Theory]
    [InlineData("19:00:01")]
    [InlineData("19:00:02")]
    public void SharedLogRejectsDifferentPlayersRegardlessOfTimestamp(string secondTime)
    {
        WithLogs([
            $"2026/12/21 19:00:01 UserConnect SteamID = STEAM_0:1:100\n2026/12/21 {secondTime} UserConnect SteamID = STEAM_0:0:200\n"
        ], paths => Assert.Null(GameIdentityLogReader.Read(paths)));
    }

    [Fact]
    public void SeparateLogsWithDifferentPlayersAreAlsoAmbiguous()
    {
        WithLogs([
            "2026/12/21 19:00:01 UserConnect SteamID = STEAM_0:1:100\n",
            "2026/12/21 20:00:01 UserConnect SteamID = STEAM_0:0:200\n"
        ], paths => Assert.Null(GameIdentityLogReader.Read(paths)));
    }

    [Fact]
    public void RepeatedConnectionsForSameAccountRemainUsable()
    {
        WithLogs([
            "2026/12/21 19:00:01 UserConnect SteamID = STEAM_0:1:100\n2026/12/21 20:00:01 UserConnect SteamID = STEAM_1:1:100\n"
        ], paths =>
        {
            var identity = Assert.IsType<GameIdentity>(GameIdentityLogReader.Read(paths));
            Assert.Equal("76561197960265929", identity.SteamId64);
            Assert.Equal(new DateTime(2026, 12, 21, 20, 0, 1), identity.ObservedAt);
        });
    }

    [Fact]
    public void MissingAndMalformedLogsDoNotInventAnIdentity()
    {
        WithLogs(["UserConnect SteamID = STEAM_0:1:100\n2026/12/21 19:00:01 UserConnect SteamID = STEAM_0:0:0\n"],
            paths => Assert.Null(GameIdentityLogReader.Read(paths.Append(paths[0] + ".missing"))));
    }

    private static void WithLogs(string[] contents, Action<string[]> assert)
    {
        var directory = Directory.CreateTempSubdirectory("corleon-identity-");
        try
        {
            var paths = contents.Select((content, index) =>
            {
                var path = Path.Combine(directory.FullName, $"client-{index}.log");
                File.WriteAllText(path, content);
                return path;
            }).ToArray();
            assert(paths);
        }
        finally { directory.Delete(recursive: true); }
    }
}
