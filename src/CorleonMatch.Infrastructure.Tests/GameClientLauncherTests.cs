using System.Net;
using CorleonMatch.Agent.GameClient;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class GameClientLauncherTests
{
    [Fact]
    public void UsesInstallationLauncherWithoutEngineOrSecurityArguments()
    {
        var root=Path.Combine(Path.GetTempPath(),"corleon-launch-test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var launcher=Path.Combine(root,GameClientLauncher.ExecutableName);
        var engine=Path.Combine(root,"cstrike_win64.exe");
        try
        {
            File.WriteAllBytes(launcher,[]);File.WriteAllBytes(engine,[]);
            var start=GameClientLauncher.Create(root);
            Assert.Equal(launcher,start.FileName);
            Assert.Equal(root,start.WorkingDirectory);
            Assert.True(start.UseShellExecute);
            Assert.Empty(start.ArgumentList);
            Assert.Equal("",start.Arguments);
            File.Delete(launcher);
            Assert.Throws<InvalidOperationException>(()=>GameClientLauncher.Create(root));
            Assert.True(File.Exists(engine)); // No direct-engine fallback or installation edits.
        }
        finally { File.Delete(launcher);File.Delete(engine);Directory.Delete(root); }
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
    public void JoinPreservesLauncherConfigurationAndUsesExplicitHandoff()
    {
        var root=Path.Combine(Path.GetTempPath(),"corleon-join-test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllBytes(Path.Combine(root,GameClientLauncher.ExecutableName),[]);
            var ini=Path.Combine(root,"rev.ini");
            const string configuration="[steamclient]\nClanTag=example\n[Loader]\nProcName=cstrike_win64.exe -steam -silent\n";
            File.WriteAllText(ini,configuration);
            var start=GameClientLauncher.CreateJoin(root,IPAddress.Parse("192.168.1.103"),27017);
            Assert.Equal(new[]{"-launch","cstrike_win64.exe -steam -silent","+connect","192.168.1.103:27017"},start.ArgumentList);
            Assert.Equal(configuration,File.ReadAllText(ini));
            Assert.Equal(GameClientLauncher.ExecutableName,Path.GetFileName(start.FileName));
            Assert.True(start.UseShellExecute);
        }
        finally { Directory.Delete(root,true); }
    }

    [Theory]
    [InlineData("[Other]\nProcName=cstrike_win64.exe")]
    [InlineData("[Loader]\nProcName=cmd.exe /c anything")]
    [InlineData("[Loader]\nProcName=../cstrike_win64.exe")]
    [InlineData("[Loader]\nProcName=cstrike_win64.exe\nProcName=hl2.exe")]
    [InlineData("[Loader]\nProcName=cstrike_win64.exe\0+quit")]
    public void InvalidConfigurationFailsClosed(string configuration)
        =>Assert.Throws<InvalidOperationException>(()=>GameClientLauncher.ReadLoaderCommand(configuration.Split('\n')));

    [Fact]
    public void LoaderCommandMustFitItsFixedBuffer()
        =>Assert.Throws<InvalidOperationException>(()=>GameClientLauncher.ReadLoaderCommand(new[]{"[Loader]","ProcName=cstrike_win64.exe "+new string('x',240)}));

    [Fact]
    public void HelperRejectsArbitraryOrMalformedCommands()
    {
        string[][] cases=[[],["--join-client","1","C:/game","127.0.0.1;quit","27017"],
            ["--join-client","not-a-pid","C:/game","127.0.0.1","27017"],
            ["--join-client","1","C:/game","127.0.0.1","27017","quit"]];
        foreach(var args in cases)Assert.Equal(2,GameClientCommand.RunHelper(args));
    }
}
