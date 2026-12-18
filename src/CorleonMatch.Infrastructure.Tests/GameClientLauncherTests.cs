using System.Net;
using CorleonMatch.Agent.Services;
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
}
