using CorleonMatch.Infrastructure.Telemetry;
using Xunit;
using Score = CorleonMatch.Infrastructure.Telemetry.SourceServerEvidenceDecoder.RoundScore;
using State = CorleonMatch.Infrastructure.Telemetry.SourceServerEvidenceDecoder.FinalState;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class OfficialRoundReconciliationTests
{
    private static SourceRound[] Rounds() =>
    [
        new(1, 0, 1, 5, 1, 15, "Restart", []),
        new(2, 1, 10, 20, 3, 7, "Completed", []),
        new(3, 1, 30, 40, 2, 8, "Completed", []),
        new(4, 1, 50, 60, 2, 8, "Completed", []),
        new(5, 1, 70, 80, 3, 7, "Completed", [])
    ];
    private static Score[] Scores() => [new(10, 1, 0), new(11, 1, 1), new(12, 2, 1), new(13, 2, 2)];
    private static State[] States() =>
        [new("Prepared", 0, 0), new("Restarting", 0, 0), new("Live", 0, 0),
         new("Paused", 1, 1), new("Live", 1, 1), new("Finalizing", 2, 2), new("MapComplete", 2, 2)];
    private static bool Check(SourceRound[]? rounds = null, Score[]? scores = null, State[]? states = null,
        int unmatched = 0, int alpha = 2, int bravo = 2) =>
        SourceOfficialRoundReconciliation.TryReconcile(rounds ?? Rounds(), unmatched,
            scores ?? Scores(), states ?? States(), 4, 2, alpha, bravo);

    [Fact]
    public void InitialRestartExcludedAndHalftimeScoresMatch() => Assert.True(Check());

    [Fact]
    public void PreviousMapMarkersDoNotInvalidateCurrentMap()
    {
        var run = Guid.NewGuid();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read($"CORLEON_ROUND run={run} map=0 seq=1 alpha=1 bravo=0\nCORLEON_ROUND run={run} map=1 seq=2 alpha=0 bravo=1", run, 1, []);
        Assert.Equal(0, decoder.InvalidLines);
        Assert.Equal(2, Assert.Single(decoder.Rounds).Sequence);
    }

    [Fact]
    public void TrailingIncompleteRoundAfterConfirmedFinalScoreIsExcluded()
    {
        SourceRound[] rounds = [.. Rounds(), new(6, 1, 90, null, null, null, "Incomplete", [])];
        Assert.True(Check(rounds: rounds));
        Assert.False(Check(rounds: rounds, states: States()[..^1]));
        Assert.False(Check(rounds: [.. rounds, new(7, 1, 100, null, null, null, "Incomplete", [])]));
    }

    [Theory]
    [InlineData("Incomplete")]
    [InlineData("Superseded")]
    [InlineData("Draw")]
    [InlineData("Unknown")]
    [InlineData("Restart")]
    public void AmbiguousCompetitiveRoundRejected(string status)
    {
        var rounds = Rounds();
        rounds[3] = rounds[3] with { Status = status };
        Assert.False(Check(rounds: rounds));
    }

    [Fact]
    public void ExtraCompletedWarmupRoundCannotBeSilentlyRemoved()
    {
        var rounds = Rounds();
        rounds[0] = rounds[0] with { Status = "Completed", Winner = 3, Reason = 7 };
        Assert.False(Check(rounds: rounds));
    }

    [Fact]
    public void OverlapAndMissingEndRejected()
    {
        var rounds = Rounds();
        rounds[2] = rounds[2] with { StartTick = 19 };
        Assert.False(Check(rounds: rounds));
        rounds = Rounds();
        rounds[4] = rounds[4] with { EndTick = null };
        Assert.False(Check(rounds: rounds));
    }

    [Fact]
    public void MissingDuplicateOrReorderedScoreRejected()
    {
        var scores = Scores();
        Assert.False(Check(scores: scores[..3]));
        scores[2] = scores[2] with { Sequence = scores[1].Sequence };
        Assert.False(Check(scores: scores));
        scores = Scores();
        (scores[1], scores[2]) = (scores[2], scores[1]);
        Assert.False(Check(scores: scores));
    }

    [Fact]
    public void ConflictingWinnerOrFinalScoreRejected()
    {
        var rounds = Rounds();
        rounds[3] = rounds[3] with { Winner = 3 };
        Assert.False(Check(rounds: rounds));
        Assert.False(Check(alpha: 3, bravo: 1));
    }

    [Fact]
    public void MissingLiveOrCompletionRejected()
    {
        Assert.False(Check(states: States().Where(x => x.Phase != "Live").ToArray()));
        Assert.False(Check(states: States()[..^1]));
        Assert.False(Check(unmatched: 1));
    }

    [Fact]
    public void ConflictingPhaseAndMidMatchRestartRejected()
    {
        var states = States();
        states[3] = new("Restarting", 1, 1);
        Assert.False(Check(states: states));
        states = States();
        states[^1] = new("MapComplete", 3, 1);
        Assert.False(Check(states: states));
    }
}
