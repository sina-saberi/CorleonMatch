using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.ValueObjects;
using CorleonMatch.Realtime.Contracts.Models;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class WarmupMapSelectionTests
{
    [Fact]
    public void SeparateWarmupMapsRepeatInOrderWithoutChangingOfficialMaps()
    {
        var tournament=Create(["aim_warmup","de_nuke"]);
        Assert.Equal(["de_dust2","de_inferno","de_train"],tournament.Maps.OrderBy(m=>m.Order).Select(m=>m.MapName));
        Assert.Equal(["aim_warmup","de_nuke","aim_warmup"],tournament.Maps.OrderBy(m=>m.Order).Select(m=>m.WarmupMapName));
        Assert.All(tournament.Maps,map=>Assert.True(map.WarmupEnabled));
    }
    [Fact]
    public void FirstMapOnlyWarmupKeepsLaterMapsForOfficialReadiness()
    {
        var tournament=Create(["aim_warmup"],false);
        Assert.Equal([true,false,false],tournament.Maps.OrderBy(m=>m.Order).Select(m=>m.WarmupEnabled));
        Assert.All(tournament.Maps,map=>Assert.Equal("aim_warmup",map.WarmupMapName));
    }
    [Fact]
    public void TooManyWarmupMapsAndWarmupOnlyOfficialMapsAreRejected()
    {
        Assert.Throws<ArgumentException>(()=>Create(["aim_warmup","de_nuke","de_aztec","de_overpass"]));
        Assert.Throws<ArgumentException>(()=>Tournament.Create("host","test","",new(2099,1,1),new(12,0),["aim_warmup"]));
    }
    [Fact]
    public void AgentResolvesLegacySameMapAndSeparateMapTransitions()
    {
        var legacy=new AgentMap(Guid.NewGuid(),"de_dust2",1,true);
        Assert.Equal("de_dust2",AgentWarmupFlow.PracticeMap(legacy));
        var separate=legacy with { WarmupMapName="aim_warmup" };
        Assert.Equal("aim_warmup",AgentWarmupFlow.PracticeMap(separate));
        Assert.True(AgentWarmupFlow.NeedsOfficialMap(separate,"aim_warmup"));
        Assert.False(AgentWarmupFlow.NeedsOfficialMap(separate,"de_dust2"));
        Assert.Equal("de_dust2",AgentWarmupFlow.PracticeMap(separate with { WarmupEnabled=false }));
    }
    private static Tournament Create(string[] warmup,bool every=true)=>Tournament.Create("host","test","",new(2099,1,1),new(12,0),
        ["de_dust2","de_inferno","de_train"],warmup:new WarmupConfiguration(beforeEveryMap:every),warmupMaps:warmup);
}
