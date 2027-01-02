using System.Net;
using CorleonMatch.Agent.GameClient;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class GameClientLauncherTests
{
    [Fact]
    public void LaunchUsesLanClientFromSelectedInstallation()
    {
        var root = Directory.CreateTempSubdirectory("corleon-launch-test-").FullName;
        try
        {
            var client = Path.Combine(root, "cstrike.exe");
            File.WriteAllBytes(client, []);
            var start = GameClientLauncher.Create(root);
            Assert.Equal(client, start.FileName);
            Assert.Equal(root, start.WorkingDirectory);
            Assert.True(start.UseShellExecute);
            Assert.Equal(new[] { "-steam", "-game", "cstrike", "-insecure", "+sv_lan", "1" }, start.ArgumentList);
            File.Delete(client);
            Assert.Throws<InvalidOperationException>(() => GameClientLauncher.Create(root));
        }
        finally { Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("192.168.1.103",27016,"connect 192.168.1.103:27016")]
    [InlineData("::1",27017,"connect [::1]:27017")]
    public void ManualJoinUsesOnlyValidatedAddressAndPort(string ip,int port,string expected)
    {
        Assert.Equal(expected,GameClientLauncher.ConnectCommand(IPAddress.Parse(ip),port));
        Assert.Throws<ArgumentOutOfRangeException>(()=>GameClientLauncher.ConnectCommand(IPAddress.Loopback,0));
    }

    [Theory]
    [InlineData("192.168.10.5:27017", "connect 192.168.10.5:27017")]
    [InlineData("[::1]:27018", "connect [::1]:27018")]
    public void AuthorizedEndpointPreservesTheCurrentPort(string value,string expected)
    {
        var endpoint=GameClientLauncher.ParseEndpoint(value);
        Assert.Equal(expected,GameClientLauncher.ConnectCommand(endpoint.Address,endpoint.Port));
    }

    [Theory]
    [InlineData("")]
    [InlineData("127.0.0.1:0")]
    [InlineData("127.0.0.1:65536")]
    [InlineData("127.0.0.1:27017;quit")]
    [InlineData("user@127.0.0.1:27017")]
    [InlineData("127.0.0.1:27017/path")]
    [InlineData("localhost:27017")]
    public void InvalidEndpointCannotBecomeAConsoleCommand(string value)
        =>Assert.Throws<InvalidOperationException>(()=>GameClientLauncher.ParseEndpoint(value));

    [Fact]
    public void JoinUsesLanClientAndAuthorizedEndpointWithoutLoadingALocalMap()
    {
        var root = Directory.CreateTempSubdirectory("corleon-join-test-").FullName;
        try
        {
            var client = Path.Combine(root, "cstrike.exe");
            File.WriteAllBytes(client, []);
            var start = GameClientLauncher.CreateJoin(root, IPAddress.Parse("192.168.1.103"), 27017);
            Assert.Equal(client, start.FileName);
            Assert.Equal(new[] { "-steam", "-game", "cstrike", "-insecure", "+sv_lan", "1",
                "+connect", "192.168.1.103:27017" }, start.ArgumentList);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void HelperRejectsArbitraryOrMalformedCommands()
    {
        string[][] cases=[[],["--join-client","1","C:/game","127.0.0.1;quit","27017"],
            ["--join-client","not-a-pid","C:/game","127.0.0.1","27017"],
            ["--join-client","1","C:/game","127.0.0.1","27017","quit"]];
        foreach(var args in cases)Assert.Equal(2,GameClientCommand.RunHelper(args));
    }
}
