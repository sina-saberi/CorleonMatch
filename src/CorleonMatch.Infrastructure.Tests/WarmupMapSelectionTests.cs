using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.ValueObjects;
using CorleonMatch.Realtime.Contracts.Models;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class WarmupMapSelectionTests
{
    [Fact]
    public void EnabledWarmupUsesEachScheduledMapInOrder()
    {
        var tournament = Create();

        Assert.True(tournament.Warmup.Enabled);
        Assert.True(tournament.Warmup.BeforeEveryMap);
        Assert.Equal(["de_dust2", "de_inferno", "de_train"], tournament.Maps.OrderBy(m => m.Order).Select(m => m.MapName));
        Assert.All(tournament.Maps, map =>
        {
            Assert.True(map.WarmupEnabled);
            Assert.Null(map.WarmupMapName);
            var agentMap = new AgentMap(map.Id, map.MapName, map.Order, map.WarmupEnabled);
            Assert.Equal(map.MapName, AgentWarmupFlow.PracticeMap(agentMap));
            Assert.False(AgentWarmupFlow.NeedsOfficialMap(agentMap, AgentWarmupFlow.PracticeMap(agentMap)));
        });
    }

    [Fact]
    public void EditingMapOrderAndWarmupAppliesToAllSlots()
    {
        var tournament = Create();
        tournament.Edit("host", false, "test", "", new(2099, 1, 1), new(12, 0), ["de_train", "de_dust2"],
            tournament.Configuration, new WarmupConfiguration(enabled: false), 10, [], []);

        Assert.False(tournament.Warmup.BeforeEveryMap);
        Assert.Equal(["de_train", "de_dust2"], tournament.Maps.OrderBy(m => m.Order).Select(m => m.MapName));
        Assert.All(tournament.Maps, map =>
        {
            Assert.False(map.WarmupEnabled);
            Assert.Null(map.WarmupMapName);
        });

        tournament.Edit("host", false, "test", "", new(2099, 1, 1), new(12, 0), ["de_train", "de_dust2"],
            tournament.Configuration, new WarmupConfiguration(), 10, ["glock"], []);
        Assert.All(tournament.Maps, map => Assert.True(map.WarmupEnabled));
    }

    [Fact]
    public void WarmupOnlyMapIsRejectedForOfficialPlay()
    {
        Assert.Throws<ArgumentException>(() => Tournament.Create("host", "test", "", new(2099, 1, 1), new(12, 0), ["aim_warmup"]));
    }

    [Fact]
    public void AgentCanStillRecoverALegacySeparateMapSnapshot()
    {
        var legacy=new AgentMap(Guid.NewGuid(),"de_dust2",1,true);
        Assert.Equal("de_dust2",AgentWarmupFlow.PracticeMap(legacy));
        var separate=legacy with { WarmupMapName="aim_warmup" };
        Assert.Equal("aim_warmup",AgentWarmupFlow.PracticeMap(separate));
        Assert.True(AgentWarmupFlow.NeedsOfficialMap(separate,"aim_warmup"));
        Assert.False(AgentWarmupFlow.NeedsOfficialMap(separate,"de_dust2"));
        Assert.Equal("de_dust2",AgentWarmupFlow.PracticeMap(separate with { WarmupEnabled=false }));
    }
    private static Tournament Create() => Tournament.Create("host", "test", "", new(2099, 1, 1), new(12, 0),
        ["de_dust2", "de_inferno", "de_train"]);
}
