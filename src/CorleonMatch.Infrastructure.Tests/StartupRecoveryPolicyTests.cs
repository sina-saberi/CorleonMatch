using CorleonMatch.Agent.Tournaments;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class StartupRecoveryPolicyTests
{
    private static ServerEvidence Interrupted()=>new(Guid.NewGuid(),"Interrupted",0,0,0,0,"de_dust2",false);

    [Fact]
    public void MissingFirstStartupProcessCanRestartWithoutInventingPreviousPhase()
    {
        var state=Interrupted();
        Assert.True(StartupRecoveryPolicy.CanRestartFirstStartup(state,true,null,false,null,["World triggered Round_Start"]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state,false,null,false,null,[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state,true,0,false,null,[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state,true,null,true,null,[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state,true,null,false,state with { Phase="Live" },[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state with { MapIndex=1 },true,null,false,null,[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state with { Alpha=1 },true,null,false,null,[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state with { Phase="Live" },true,null,false,null,[]));
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state with { Recording=true },true,null,false,null,[]));
    }

    [Theory]
    [InlineData("CORLEON run={0} map=0 phase=Live")]
    [InlineData("CORLEON run={0} map=0 phase=Restarting")]
    [InlineData("CMCAP v=1 run={0} map=0 kind=begin")]
    [InlineData("CORLEON_ROUND run={0} map=0 alpha=0 bravo=1")]
    [InlineData("CORLEON run={0} map=1 phase=Warmup")]
    [InlineData("CORLEON run=invalid map=0 phase=Prepared")]
    public void OfficialOrAmbiguousNativeEvidenceBlocksRestart(string format)
    {
        var state=Interrupted();
        Assert.False(StartupRecoveryPolicy.CanRestartFirstStartup(state,true,null,false,null,[string.Format(format,state.RunId)]));
    }

    [Fact]
    public void OtherRunsAndPreMatchMarkersAreNotOfficialEvidenceForThisRun()
    {
        var state=Interrupted();
        Assert.True(StartupRecoveryPolicy.CanRestartFirstStartup(state,true,null,false,null,
            [$"CORLEON run={state.RunId} map=0 phase=Prepared",$"CORLEON run={state.RunId} map=0 phase=Warmup",
                $"CORLEON_ID run={state.RunId} app=player userid=2",$"CORLEON run={Guid.NewGuid()} map=0 phase=Live"]));
    }
}
