using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class RecordedRoundBoundaryTests
{
    private static readonly Guid Run = Guid.Parse("b8b73590-5571-4ec5-8289-4f3d9acabe50");
    private static SourceGameEvent End(int tick, int reason = 11, int winner = 3, string message = "#Target_Saved") =>
        new(tick, 0, "round_end", new Dictionary<string, object> { ["reason"] = reason, ["winner"] = winner, ["message"] = message });
    private static SourceGameEvent Start(int tick) => new(tick, 0, "round_start", new Dictionary<string, object>());

    // Reduced boundary sequences from the retained Sable Eagle demo records.
    private static SourceRoundDecoder Recorded(bool inferno = false, SourceGameEvent? leading = null)
    {
        var decoder = new SourceRoundDecoder();
        decoder.Observe(leading ?? End(inferno ? 4 : 2));
        var boundaries = inferno
            ? new[] { (185, 5410, 7, 3), (5748, 10246, 6, 3), (10581, 14809, 8, 2) }
            : new[] { (132, 3055, 7, 3), (3393, 6152, 7, 3), (6530, 10321, 8, 2), (10660, 14170, 8, 2) };
        foreach (var (start, end, reason, winner) in boundaries)
        {
            decoder.Observe(Start(start));
            decoder.Observe(End(end, reason, winner, reason == 6 ? "#Bomb_Defused" : winner == 3 ? "#CTs_Win" : "#Terrorists_Win"));
        }
        if (inferno) decoder.Observe(Start(15145));
        decoder.Complete();
        return decoder;
    }

    private static string Restart(int map, Guid? run = null) =>
        $"CORLEON run={run ?? Run} map={map} seq=3 phase=Restarting alpha=0 bravo=0\n" +
        "Team \"CT\" triggered \"Target_Saved\" (CT \"9494\") (T \"0\")\nWorld triggered \"Round_End\"\n";
    private static SourceServerEvidenceDecoder Server(int map = 0, string? startup = null)
    {
        var server = new SourceServerEvidenceDecoder();
        var phases = (startup ?? Restart(map)) + $"CORLEON run={Run} map={map} seq=4 phase=Live alpha=0 bravo=0\n";
        for (var i = 1; i <= 4; i++) phases += $"CORLEON_ROUND run={Run} map={map} seq={i + 4} alpha={i} bravo=0\n";
        phases += $"CORLEON run={Run} map={map} seq=9 phase=Finalizing alpha=4 bravo=0\n" +
            $"CORLEON run={Run} map={map} seq=10 phase=MapComplete alpha=4 bravo=0\n";
        server.Read(phases, Run, map, []);
        return server;
    }

    private static bool Reconcile(SourceRoundDecoder demo, SourceServerEvidenceDecoder server) =>
        SourceOfficialRoundReconciliation.TryReconcile(demo.Rounds, demo.UnmatchedEnds,
            server.Rounds, server.FinalStates, 4, 2, 4, 0, demo.LeadingEnds, server.RestartTargetSavedEnds);

    [Fact]
    public void RecordedDust2WarmupEndRequiresMatchingRestartProof()
    {
        var demo = Recorded();
        Assert.Equal(1, demo.UnmatchedEnds); // Still preserved in diagnostics.
        Assert.Equal(4, demo.Rounds.Count(r => r.Status == "Completed"));
        Assert.True(Reconcile(demo, Server()));
        Assert.False(Reconcile(demo, Server(startup: "")));
    }

    [Fact]
    public void RecordedInfernoMissingFinalRoundStaysUnavailable()
    {
        var demo = Recorded(inferno: true);
        Assert.Equal(3, demo.Rounds.Count(r => r.Status == "Completed"));
        Assert.Equal("Incomplete", demo.Rounds[^1].Status);
        Assert.False(Reconcile(demo, Server(1)));
    }

    [Theory]
    [InlineData(7, 3, "#Target_Saved")]
    [InlineData(11, 2, "#Target_Saved")]
    [InlineData(11, 3, "#CTs_Win")]
    public void ArbitraryLeadingEndsRemainRejected(int reason, int winner, string message) =>
        Assert.False(Reconcile(Recorded(leading: End(2, reason, winner, message)), Server()));

    [Fact]
    public void MidMatchOrDuplicateUnmatchedEndCannotUseStartupExclusion()
    {
        var demo = Recorded();
        demo.Observe(End(15000));
        Assert.Equal(2, demo.UnmatchedEnds);
        Assert.Single(demo.LeadingEnds);
        Assert.False(Reconcile(demo, Server()));
        Assert.False(Reconcile(Recorded(), Server(startup: Restart(0) + Restart(0))));
    }

    [Fact]
    public void OtherMapOrRunCannotSupplyRestartProof()
    {
        Assert.False(Reconcile(Recorded(), Server(startup: Restart(1))));
        Assert.False(Reconcile(Recorded(), Server(startup: Restart(0, Guid.NewGuid()))));
    }

    [Fact]
    public void TargetSavedDuringLiveDoesNotBecomeRestartProof()
    {
        var server = Server(startup: "");
        server.Read("Team \"CT\" triggered \"Target_Saved\"\nWorld triggered \"Round_End\"", Run, 0, []);
        Assert.Equal(0, server.RestartTargetSavedEnds);
        Assert.False(Reconcile(Recorded(), server));
    }
}
