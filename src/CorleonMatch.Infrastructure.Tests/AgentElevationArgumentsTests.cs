using CorleonMatch.Agent;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class AgentElevationArgumentsTests
{
    [Theory]
    [InlineData("http://localhost:5072")]
    [InlineData("http://127.0.0.1:5072/")]
    [InlineData("https://corleon.example/")]
    public void ElevationRetainsBackendAndHelperPathsWithoutInheritedEnvironment(string origin)
    {
        string[] helper = ["--provision-server-dependencies", @"D:\Games with spaces\CS Source"];
        // The receiving process starts with no launch-profile configuration;
        // the command-line handoff is sufficient to reconstruct the same origin.
        var received = AgentElevation.ReadStartupArguments(AgentElevation.WithBackendOrigin(helper, origin));
        Assert.Equal(origin, received.BackendOrigin);
        Assert.Equal(helper, received.Arguments);
    }

    [Theory]
    [InlineData("http://remote.example/")]
    [InlineData("https://user:password@corleon.example/")]
    [InlineData("https://corleon.example/?token=secret")]
    [InlineData("https://corleon.example/#secret")]
    [InlineData("https://corleon.example/nested")]
    [InlineData("file:///C:/config")]
    public void InvalidOrCredentialBearingOriginsAreNeverRelayedOrAccepted(string origin)
    {
        Assert.Throws<ArgumentException>(() => AgentElevation.WithBackendOrigin([], origin));
        Assert.Throws<ArgumentException>(() => AgentElevation.ReadStartupArguments(["--agent-backend-origin", origin]));
    }

    [Fact]
    public void MissingOriginDoesNotDisturbDesktopOrUpdateHelperArguments()
    {
        string[] helper = ["--cleanup-update", @"D:\Agent path\staged.exe", @"D:\Agent path\backup.exe"];
        var received = AgentElevation.ReadStartupArguments(AgentElevation.WithBackendOrigin(helper, null));
        Assert.Null(received.BackendOrigin);
        Assert.Equal(helper, received.Arguments);
        Assert.Throws<ArgumentException>(() => AgentElevation.ReadStartupArguments(["--agent-backend-origin"]));
    }
}
