using System.Text.Json;
using System.Net;
using System.Net.Http.Headers;
using CorleonMatch.Agent.GameServer;
using CorleonMatch.Agent.Tournaments;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Realtime.Contracts.Models;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class AgentPresentationTests
{
    [Fact]
    public async Task LargeMapUsesRestrictedHttpDownloadWhileSmallMapUsesNativeTransfer()
    {
        var root = Directory.CreateTempSubdirectory("corleon-fastdl-");
        try
        {
            var maps = Directory.CreateDirectory(Path.Combine(root.FullName, "cstrike", "maps")).FullName;
            await File.WriteAllBytesAsync(Path.Combine(maps, "small.bsp"), [1, 2, 3]);
            Assert.Null(await FastMapDownloads.StartAsync(root.FullName, ["small"], IPAddress.Loopback, CancellationToken.None));
            await using (var large = File.Create(Path.Combine(maps, "large.bsp")))
                large.SetLength(65L * 1024 * 1024);
            await File.WriteAllBytesAsync(Path.Combine(maps, "unrelated.bsp"), [4, 5, 6]);
            await using var server = await FastMapDownloads.StartAsync(root.FullName, ["small", "large"], IPAddress.Loopback, CancellationToken.None);
            Assert.NotNull(server);
            using var client = new HttpClient { BaseAddress = new Uri(server.BaseUrl) };
            using var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "maps/large.bsp"));
            Assert.Equal(HttpStatusCode.OK, head.StatusCode);
            Assert.Equal(65L * 1024 * 1024, head.Content.Headers.ContentLength);
            using var request = new HttpRequestMessage(HttpMethod.Get, "maps/large.bsp");
            request.Headers.Range = new RangeHeaderValue(0, 3);
            using var range = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.PartialContent, range.StatusCode);
            Assert.Equal(4, (await range.Content.ReadAsByteArrayAsync()).Length);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("maps/unrelated.bsp")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("maps/../cfg/server.cfg")).StatusCode);
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public void MapResetClearsOnlyAnIncompleteMapAfterExplicitTransition()
    {
        var run = TournamentRun.Claim(Guid.NewGuid(), Guid.NewGuid(), "operator");
        const string previous = """[{"MapIndex":0,"Alpha":3,"Bravo":1}]""";
        run.Observe("Live", 0, 1, 2, 1, "", "[]");
        run.Observe("MapComplete", 0, 2, 3, 1, "", previous);
        Assert.Throws<InvalidOperationException>(() => run.Observe("Resetting", 0, 3, 3, 1, "", previous));
        run.Observe("Warmup", 1, 3, 0, 0, "", previous);
        run.Observe("Live", 1, 4, 1, 0, "", previous);
        Assert.Throws<InvalidOperationException>(() => run.Observe("Warmup", 1, 5, 0, 0, "", previous));
        run.Observe("Resetting", 1, 5, 1, 0, "", previous);
        Assert.Throws<InvalidOperationException>(() => run.Observe("Live", 1, 6, 1, 0, "", previous));
        run.Observe("Warmup", 1, 6, 0, 0, "", previous);
        Assert.Equal(0, run.Alpha);
        Assert.Equal(1, run.MapIndex);
        Assert.Equal(previous, run.ResultsJson);
    }

    [Fact]
    public void WarmupWithdrawalPreservesOtherLogicalAssignmentsAndRejectsAnEmptyTeam()
    {
        var tournament = Tournament.Create("host", "Office match", "", new(2026, 12, 20), new(12, 0), ["de_dust2"], capacity: 4);
        foreach (var id in new[] { "a1", "a2", "b1", "b2" })
        { tournament.Join(id); tournament.SetReady(id, true); }
        tournament.AssignTeams("host", true, ["a1", "a2"], ["b1", "b2"]);
        tournament.Start("host", true);
        var a2 = tournament.Participants.Single(p => p.UserId == "a2");
        var alpha = tournament.TeamMembers.Single(m => m.ParticipantId == a2.Id).TeamId;
        tournament.WithdrawDuringWarmup("host", true, "a1");
        Assert.Equal(ParticipantStatus.Withdrawn, tournament.Participants.Single(p => p.UserId == "a1").Status);
        Assert.Equal(alpha, tournament.TeamMembers.Single(m => m.ParticipantId == a2.Id).TeamId);
        Assert.Throws<InvalidOperationException>(() => tournament.WithdrawDuringWarmup("host", true, "a2"));
        Assert.Equal(ParticipantStatus.Ready, a2.Status);
    }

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

    [Theory]
    [InlineData(0,"Warmup",0,false,"APPPPPP")]
    [InlineData(0,"Live",0,false,"CAPPPPP")]
    [InlineData(0,"Live",2,false,"CAPPPPP")]
    [InlineData(0,"Live",2,true,"CCAPPPP")]
    [InlineData(1,"Warmup",0,false,"CCCAPPP")]
    [InlineData(1,"Live",0,false,"CCCCAPP")]
    [InlineData(1,"Live",2,true,"CCCCCAP")]
    [InlineData(1,"Finalizing",4,true,"CCCCCCA")]
    [InlineData(1,"MapComplete",4,true,"CCCCCCA")]
    [InlineData(1,"Completed",4,true,"CCCCCCC")]
    public void HighlightFollowsTheConfirmedMilestoneSequence(int map,string phase,int score,bool halftime,string expected)
    {
        var archive=map==1?"[{\"MapIndex\":0,\"Alpha\":4,\"Bravo\":0}]":null;
        var phases=AgentTournamentPresentation.Phases(Detail(),State(map,phase,score,halftime),archive,[0,1],map==1?[0]:[]);
        var actual=new string(phases.Select(p=>p.State switch
        {
            AgentPhaseState.Completed=>'C',AgentPhaseState.Current=>'A',AgentPhaseState.Pending=>'P',_=>'U'
        }).ToArray());
        Assert.Equal(expected,actual);
        Assert.Equal(expected.Contains('A')?1:0,phases.Count(p=>p.State==AgentPhaseState.Current));
        if(phase is "Live" or "Finalizing" or "MapComplete" or "Completed")
            Assert.Equal((score,0),phases[map*3+2].Score);
    }

    [Theory]
    [InlineData("Paused")]
    [InlineData("Interrupted")]
    public void ObservedHalftimeSurvivesRecoveryWithoutFinishingTheMap(string phase)
    {
        var phases=AgentTournamentPresentation.Phases(Detail(),State(phase:phase,alpha:2),null,[0],[0]);
        Assert.Equal(AgentPhaseState.Completed,phases[1].State);
        Assert.Equal(AgentPhaseState.Current,phases[2].State);
        Assert.Equal((2,0),phases[2].Score);
        Assert.Single(phases,p=>p.State==AgentPhaseState.Current);
    }

    [Fact]
    public void IncompleteFinalScoreCannotHighlightMatchEnd()
    {
        var phases=AgentTournamentPresentation.Phases(Detail(),State(1,"Finalizing",3,true),
            "[{\"MapIndex\":0,\"Alpha\":4,\"Bravo\":0}]",[0,1],[0,1]);
        Assert.Equal(AgentPhaseState.Pending,phases[^1].State);
        Assert.NotEqual(AgentPhaseState.Completed,phases[5].State);
    }

    [Fact]
    public void FinalMapDrainCanHighlightEndWithoutInventingMissingArchiveCompletion()
    {
        var phases=AgentTournamentPresentation.Phases(Detail(),State(1,"Finalizing",4,true),null,[1],[1]);
        Assert.NotEqual(AgentPhaseState.Completed,phases[2].State);
        Assert.Equal(AgentPhaseState.Completed,phases[5].State);
        Assert.Equal(AgentPhaseState.Current,phases[^1].State);
    }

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
        Assert.Equal(AgentPhaseState.Pending, phases[5].State);
        Assert.Equal((1, 0), phases[5].Score);
        Assert.Equal(AgentPhaseState.Current, phases[4].State);
        Assert.Equal(AgentPhaseState.Pending, phases[^1].State);
    }

    [Fact]
    public void MilestonesAreChronologicalAndHalftimeDoesNotFinishTheMap()
    {
        var phases=AgentTournamentPresentation.Phases(Detail(),State(alpha:2,halftime:true),null,[0],[]);
        Assert.Equal(new[]{"Warmup","Halftime switch","de_dust2","Warmup","Halftime switch","de_inferno","Match end"},phases.Select(p=>p.Name));
        Assert.Equal(AgentPhaseState.Completed,phases[1].State);
        Assert.Equal(AgentPhaseState.Current,phases[2].State);
        Assert.All(phases.Skip(3),p=>Assert.Equal(AgentPhaseState.Pending,p.State));
    }

    [Theory]
    [InlineData("Finalizing")]
    [InlineData("MapComplete")]
    public void FinalOfficialRoundCompletesOnlyItsMap(string phase)
    {
        var phases=AgentTournamentPresentation.Phases(Detail(),State(phase:phase,alpha:4),null,[0],[0]);
        Assert.All(phases.Take(3),p=>Assert.Equal(AgentPhaseState.Completed,p.State));
        Assert.Equal(AgentPhaseState.Current,phases[3].State);
        Assert.All(phases.Skip(4),p=>Assert.Equal(AgentPhaseState.Pending,p.State));
    }

    [Fact]
    public void RestartAndInterruptedRecoveryDoNotInventAMapOrHalfCompletion()
    {
        foreach(var state in new[]{State(phase:"Restarting",alpha:0),State(phase:"Interrupted",alpha:2)})
        {
            var phases=AgentTournamentPresentation.Phases(Detail(),state,null,[0],[]);
            Assert.Equal(AgentPhaseState.Completed,phases[0].State);
            Assert.DoesNotContain(phases.Skip(1),p=>p.State==AgentPhaseState.Completed);
            Assert.Equal(AgentPhaseState.Current,phases[1].State);
            Assert.Equal(AgentPhaseState.Pending,phases[2].State);
        }
        var nextWarmup=AgentTournamentPresentation.Phases(Detail(),State(1,"Warmup",0),"[{\"MapIndex\":0,\"Alpha\":4,\"Bravo\":0}]",[0,1],[0]);
        Assert.All(nextWarmup.Take(3),p=>Assert.Equal(AgentPhaseState.Completed,p.State));
        Assert.Equal(AgentPhaseState.Current,nextWarmup[3].State);
        Assert.All(nextWarmup.Skip(4),p=>Assert.Equal(AgentPhaseState.Pending,p.State));
    }

    [Fact]
    public void UnobservedWarmupAndHalftimeAreNeverInventedAsCompleted()
    {
        var phases = AgentTournamentPresentation.Phases(Detail(), State(alpha: 2), null, [], []);
        Assert.Equal(AgentPhaseState.Unknown, phases[0].State);
        Assert.Equal(AgentPhaseState.Current, phases[1].State);
        phases = AgentTournamentPresentation.Phases(Detail(), State(alpha: 2, halftime: true), null, [0], []);
        Assert.Equal(AgentPhaseState.Completed, phases[0].State);
        Assert.Equal(AgentPhaseState.Completed, phases[1].State);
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

    [Theory]
    [InlineData("Casual")]
    [InlineData("Deathmatch")]
    public void StandaloneSessionsStartWithoutPracticeOrTournamentMilestones(string kind)
    {
        var detail = Detail();
        var session = detail with
        {
            Tournament = detail.Tournament with { Kind = kind },
            Maps = [detail.Maps[0] with { WarmupEnabled = false }],
            Warmup = detail.Warmup with { Enabled = false }
        };
        Assert.True(AgentWarmupFlow.IsStandalone(session));
        Assert.False(AgentWarmupFlow.IsStandalone(detail));
        Assert.Equal("start", AgentWarmupFlow.NextAction("Upcoming", true));
        Assert.Equal("start", AgentWarmupFlow.NextAction("Prepared", true));
        Assert.Null(AgentWarmupFlow.NextAction("Warmup", true));
        Assert.Null(AgentWarmupFlow.NextAction("Live", true));
        var phases = AgentTournamentPresentation.Phases(session, State(), null, [], []);
        Assert.Equal(["de_dust2", "Match end"], phases.Select(p => p.Name));
        Assert.Equal(kind == "Casual", phases[0].Score.HasValue);
    }

    [Fact]
    public void WarmupConfigurationSupportsFirstMapOnlyOrEveryMapPractice()
    {
        var detail=Detail();
        Assert.True(AgentWarmupFlow.IsConfigured(detail));
        Assert.False(AgentWarmupFlow.IsConfigured(null));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Warmup=detail.Warmup with { Enabled=false } }));
        Assert.True(AgentWarmupFlow.IsConfigured(detail with { Warmup=detail.Warmup with { BeforeEveryMap=false } }));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Maps=[detail.Maps[0],detail.Maps[1] with { WarmupEnabled=false }] }));
        Assert.False(AgentWarmupFlow.IsConfigured(detail with { Maps=[] }));
        Assert.True(AgentWarmupFlow.IsConfigured(detail with { Maps=[detail.Maps[0]],Warmup=detail.Warmup with { BeforeEveryMap=false } }));
    }

    private static string Rows(ServerEvidence state, bool? firstAlive = false, bool? firstReady = true) => string.Join('\n',
        new[] { new LivePlayerState(state.RunId, state.MapIndex, state.SnapshotTick!.Value, state.RoundSerial!.Value, "player-a", 2, 123, 3, firstAlive, firstReady),
            new LivePlayerState(state.RunId, state.MapIndex, state.SnapshotTick.Value, state.RoundSerial.Value, "player-b", 3, 124, 2, true, true) }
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
    public void OfficialStartRequiresEveryRosterPlayerWarmupReadyOnTheAssignedTeam()
    {
        var roster = Detail().Roster;
        var state = State();
        var ready = LivePlayerSnapshot.Parse(Rows(state, true), state, roster);
        Assert.True(LivePlayerSnapshot.RosterReady(roster, ready));
        Assert.False(LivePlayerSnapshot.RosterReady([], []));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, ready.Take(1).ToArray()));
        Assert.True(LivePlayerSnapshot.RosterReady(roster, [ready[0] with { Alive = false }, ready[1]]));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, [ready[0] with { Ready = false }, ready[1]]));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, [ready[0] with { Ready = null }, ready[1]]));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, [ready[0] with { Team = 2 }, ready[1]]));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, [ready[0], ready[0]]));
    }

    [Fact]
    public void WarmupDeathsDoNotToggleReadinessButLostSpawnEvidenceDoes()
    {
        var state = State();
        var roster = Detail().Roster;
        foreach (var alive in new[] { true, false, false, true })
        {
            var players = LivePlayerSnapshot.Parse(Rows(state, alive), state, roster);
            Assert.True(LivePlayerSnapshot.RosterReady(roster, players));
        }
        // A reconnect, team change or fresh map clears the plugin's ready flag.
        Assert.False(LivePlayerSnapshot.RosterReady(roster, LivePlayerSnapshot.Parse(Rows(state, true, false), state, roster)));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, LivePlayerSnapshot.Parse(Rows(state, true, null), state, roster)));
        // Older plugins have no readiness field and cannot enable official start.
        var legacy = Rows(state, true).Replace(",\"ready\":true", "", StringComparison.Ordinal);
        Assert.False(LivePlayerSnapshot.RosterReady(roster, LivePlayerSnapshot.Parse(legacy, state, roster)));
    }

    [Fact]
    public void ConfirmedAbsenceAllowsUnevenTeamsButNeverAnEmptyTeam()
    {
        var roster = Detail().Roster.Append(new AgentRosterMember("away", "Alpha", "id", "Away")).ToArray();
        var state = State() with { AbsenceCount = 1 };
        var players = LivePlayerSnapshot.Parse(Rows(state, true), state, roster);
        const string absence = """CM_ABSENCE {"playerId":"away","absent":true,"requestedAbsent":true}""";
        var parsed = LivePlayerSnapshot.ParseAttendance(absence, state, roster);
        Assert.NotNull(parsed);
        Assert.Equal("away", Assert.Single(parsed).PlayerId);
        Assert.False(LivePlayerSnapshot.RosterReady(roster, players));
        Assert.True(LivePlayerSnapshot.RosterReady(roster, players, ["away"]));
        Assert.False(LivePlayerSnapshot.RosterReady(roster, players.Take(1).ToArray(), ["away", "player-b"]));
        Assert.Null(LivePlayerSnapshot.ParseAttendance("", state, roster));
        Assert.Null(LivePlayerSnapshot.ParseAttendance(absence + "\n" + absence, state, roster));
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
