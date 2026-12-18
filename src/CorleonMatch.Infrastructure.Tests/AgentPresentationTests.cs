using System.Text.Json;
using CorleonMatch.Agent.Services;
using CorleonMatch.Realtime.Contracts.Models;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class AgentPresentationTests
{
    private static AgentTournamentDetail Detail() => new(
        new(Guid.NewGuid(), Guid.NewGuid(), "Tournament", "Ongoing", new(2026, 12, 18), new(12, 0), true, true, "Alpha"),
        2, new(4, 2, 120, 20, 0, 40, 800, true, true),
        new(true, true, true, "Random", true, true, true),
        [new(Guid.NewGuid(), "de_dust2", 0, true), new(Guid.NewGuid(), "de_inferno", 1, true)],
        ["usp"], [], [new("player-a", "Alpha", null, "A", true), new("player-b", "Bravo", "human-id", "B")],
        null, "", "operator", false, 2, 2, "Ready", []);

    private static ServerEvidence State(int map = 0, string phase = "Live", int alpha = 1, bool halftime = false) =>
        new(Guid.NewGuid(), phase, map, 10, alpha, 0, map == 0 ? "de_dust2" : "de_inferno", true,
            SnapshotTick: 100, RoundSerial: 2, PlayerCount: 2, HalftimeComplete: halftime);

    [Fact]
    public void ListHasFourUniqueActiveItemsAndRetainsOwnedTournament()
    {
        var template = Detail().Tournament;
        var input = Enumerable.Range(0, 8).Select(i => template with { Id = Guid.NewGuid(), Status = i == 0 ? "Completed" : "Upcoming" }).ToArray();
        var visible = AgentTournamentPresentation.VisibleTournaments(input.Concat([input[1]]), input[7].Id);
        Assert.Equal(4, visible.Length);
        Assert.Equal(input[7].Id, visible[0].Id);
        Assert.DoesNotContain(visible, p => p.Status == "Completed");
        Assert.Equal(4, visible.Select(p => p.Id).Distinct().Count());
        Assert.Empty(AgentTournamentPresentation.VisibleTournaments([], null));
        Assert.Single(AgentTournamentPresentation.VisibleTournaments([template], null));
    }

    [Fact]
    public void ActualCompletedPhasesStayDoneWhenSecondMapIsLive()
    {
        var phases = AgentTournamentPresentation.Phases(Detail(), State(1), "[{\"MapIndex\":0,\"Alpha\":4,\"Bravo\":0}]", [0, 1], [0]);
        Assert.All(phases.Take(4), p => Assert.Equal(AgentPhaseState.Completed, p.State));
        Assert.Equal(AgentPhaseState.Current, phases[4].State);
        Assert.Equal((1, 0), phases[4].Score);
        Assert.Equal(AgentPhaseState.Pending, phases[5].State);
        Assert.Equal(AgentPhaseState.Pending, phases[^1].State);
    }

    [Fact]
    public void UnobservedWarmupAndHalftimeAreNeverInventedAsCompleted()
    {
        var phases = AgentTournamentPresentation.Phases(Detail(), State(alpha: 2), null, [], []);
        Assert.Equal(AgentPhaseState.Unknown, phases[0].State);
        Assert.Equal(AgentPhaseState.Pending, phases[2].State);
        phases = AgentTournamentPresentation.Phases(Detail(), State(alpha: 2, halftime: true), null, [0], []);
        Assert.Equal(AgentPhaseState.Completed, phases[0].State);
        Assert.Equal(AgentPhaseState.Completed, phases[2].State);
    }

    [Fact]
    public void CurrentWarmupFutureMapAndInvalidArchiveHaveDistinctStates()
    {
        var phases = AgentTournamentPresentation.Phases(Detail(), State(phase: "Warmup", alpha: 0), "invalid", [], []);
        Assert.Equal(AgentPhaseState.Current, phases[0].State);
        Assert.All(phases.Skip(1), p => Assert.Equal(AgentPhaseState.Pending, p.State));
        phases = AgentTournamentPresentation.Phases(Detail(), null, "[{\"MapIndex\":0,\"Alpha\":1,\"Bravo\":0}]", [], []);
        Assert.DoesNotContain(phases, p => p.State == AgentPhaseState.Completed);
    }

    [Theory]
    [InlineData("[null]")]
    [InlineData("[{\"MapIndex\":0,\"Alpha\":4,\"Bravo\":0},{\"MapIndex\":0,\"Alpha\":0,\"Bravo\":4}]")]
    public void InvalidOrConflictingArchivesCannotCompleteAMap(string archive)
    {
        var phases=AgentTournamentPresentation.Phases(Detail(),null,archive,[],[]);
        Assert.DoesNotContain(phases,p=>p.State==AgentPhaseState.Completed);
    }

    [Fact]
    public void FinalResultNeedsAllMapsAndPhaseWindowKeepsCurrentVisible()
    {
        var phases = AgentTournamentPresentation.Phases(Detail(), State(1, "Completed", 4), "[{\"MapIndex\":0,\"Alpha\":4,\"Bravo\":0}]", [0, 1], [0, 1]);
        Assert.Equal(AgentPhaseState.Completed, phases[^1].State);
        phases = AgentTournamentPresentation.Phases(Detail(), State(1, "Completed", 4), null, [1], [1]);
        Assert.NotEqual(AgentPhaseState.Completed, phases[^1].State);
        var window = AgentTournamentPresentation.PhaseWindow(Enumerable.Range(0, 12).ToArray(), 4, 10);
        Assert.Equal(4, window.Length);
        Assert.Contains(10, window);
        Assert.Empty(AgentTournamentPresentation.PhaseWindow(phases, 0, 1));
    }

    [Theory]
    [InlineData("Upcoming", "warmup", false)]
    [InlineData("Prepared", "warmup", false)]
    [InlineData("Warmup", "start", true)]
    [InlineData("Live", null, false)]
    [InlineData("Paused", null, false)]
    [InlineData("Restarting", null, false)]
    [InlineData("MapComplete", null, false)]
    [InlineData("Completed", null, false)]
    [InlineData("Interrupted", null, false)]
    public void OneStartActionRequiresActualWarmupBeforeOfficialPlay(string phase,string? action,bool official)
    {
        Assert.Equal(action,AgentWarmupFlow.NextAction(phase));
        Assert.Equal(official,AgentWarmupFlow.CanStartOfficial(phase));
    }

    [Fact]
    public void MandatoryWarmupConfigurationCoversEveryMapBeforeServerStartup()
    {
        var detail=Detail();
        Assert.True(AgentWarmupFlow.IsConfigured(detail));
        Assert.False(AgentWarmupFlow.IsConfigured(null));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Warmup=detail.Warmup with { Enabled=false } }));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Warmup=detail.Warmup with { BeforeEveryMap=false } }));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Maps=[detail.Maps[0],detail.Maps[1] with { WarmupEnabled=false }] }));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Maps=[] }));
        Assert.True(AgentWarmupFlow.IsConfigured(detail with { Maps=[detail.Maps[0]],Warmup=detail.Warmup with { BeforeEveryMap=false } }));
    }

    private static string Rows(ServerEvidence state, bool? firstAlive = false) => string.Join('\n',
        new[] { new LivePlayerState(state.RunId, state.MapIndex, state.SnapshotTick!.Value, state.RoundSerial!.Value, "player-a", 2, 123, 3, firstAlive),
            new LivePlayerState(state.RunId, state.MapIndex, state.SnapshotTick.Value, state.RoundSerial.Value, "player-b", 3, 124, 2, true) }
        .Select(p => "CM_PLAYER_STATE " + JsonSerializer.Serialize(p, new JsonSerializerOptions(JsonSerializerDefaults.Web))));

    [Fact]
    public void LiveSnapshotDistinguishesDeadAliveAndRespawnForBotsAndHumans()
    {
        var state = State();
        var players = LivePlayerSnapshot.Parse(Rows(state), state, Detail().Roster);
        Assert.Equal(2, players.Length);
        Assert.False(players[0].Alive);
        Assert.True(players[1].Alive);
        Assert.True(LivePlayerSnapshot.Parse(Rows(state, true), state, Detail().Roster)[0].Alive);
    }

    [Fact]
    public void MissingMalformedDuplicateOrWrongContextSnapshotsFailClosed()
    {
        var state = State();
        foreach (var response in new[] { "", "CM_PLAYER_STATE {invalid}", Rows(state, null),
            Rows(state).Split('\n')[0], Rows(state) + "\n" + Rows(state),
            Rows(state with { RunId = Guid.NewGuid() }), Rows(state with { MapIndex = 1 }),
            Rows(state with { RoundSerial = 3 }), Rows(state).Replace("player-a", "unknown-player"),
            Rows(state).Replace("\"serial\":124", "\"serial\":123") })
            Assert.Empty(LivePlayerSnapshot.Parse(response, state, Detail().Roster));
        Assert.Empty(LivePlayerSnapshot.Parse(Rows(state), state with { PlayerCount = null }, Detail().Roster));
    }

    [Fact]
    public void StalePriorRoundPriorMapAndInterruptedStateCannotShowDeath()
    {
        var state = State();
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(LivePlayerSnapshot.IsCurrent(state, state, now, now.AddSeconds(4)));
        Assert.False(LivePlayerSnapshot.IsCurrent(state, state, now, now.AddSeconds(6)));
        Assert.False(LivePlayerSnapshot.IsCurrent(state, state, now, now.AddSeconds(-1)));
        Assert.False(LivePlayerSnapshot.IsCurrent(state with { RoundSerial = 3 }, state, now, now));
        Assert.False(LivePlayerSnapshot.IsCurrent(state with { MapIndex = 1 }, state, now, now));
        Assert.False(LivePlayerSnapshot.IsCurrent(state with { Phase = "Interrupted" }, state, now, now));
    }
}
