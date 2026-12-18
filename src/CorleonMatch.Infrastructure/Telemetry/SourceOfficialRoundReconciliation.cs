namespace CorleonMatch.Infrastructure.Telemetry;

public static class SourceOfficialRoundReconciliation
{
    public static bool TryReconcile(IReadOnlyList<SourceRound> rounds, int unmatchedEnds,
        IReadOnlyList<SourceServerEvidenceDecoder.RoundScore> scores,
        IReadOnlyList<SourceServerEvidenceDecoder.FinalState> states,
        int expectedRounds, int switchAfter, int finalAlpha, int finalBravo,
        IReadOnlyList<SourceGameEvent>? leadingEnds = null, int restartTargetSavedEnds = 0)
    {
        // tv_record starts before mp_restartgame. A matching native log can prove
        // that one leading Target_Saved end belongs to that initial restart.
        // Never discard mid-match ends, an arbitrary completed prefix, or a
        // leading end without its exact payload and independent restart proof.
        var initialRestart = restartTargetSavedEnds == 1 && leadingEnds is { Count: 1 } && rounds.Count > 0 &&
            leadingEnds[0] is { Name: "round_end", Tick: >= 0 } initial && initial.Tick < rounds[0].StartTick &&
            initial.Fields.TryGetValue("reason", out var initialReason) && initialReason is 11 &&
            initial.Fields.TryGetValue("winner", out var initialWinner) && initialWinner is 3 &&
            initial.Fields.TryGetValue("message", out var initialMessage) && initialMessage is "#Target_Saved";
        if (unmatchedEnds != (initialRestart ? 1 : 0) || expectedRounds < 2 || switchAfter < 1 ||
            switchAfter >= expectedRounds || scores.Count != expectedRounds ||
            finalAlpha < 0 || finalBravo < 0 || finalAlpha + (long)finalBravo != expectedRounds)
            return false;

        // A demo begins with the engine restart, not with competitive warmup.
        // Never select a convenient suffix of completed rounds: ambiguity fails closed.
        var candidates = rounds.Where(x => x.Status == "Completed").ToArray();
        if (candidates.Length != expectedRounds) return false;
        var started = false;
        var previousEnd = -1;
        foreach (var round in rounds)
        {
            // The engine may open one noncompetitive round before recording stops.
            if (round == rounds[^1] && round.Status == "Incomplete" && round.EndTick is null &&
                round.Winner is null && round.Reason is null && started && round.StartTick >= previousEnd)
                continue;
            if (round.StartTick < previousEnd || round.EndTick is not int end || end <= round.StartTick)
                return false;
            previousEnd = end;
            if (round.Status == "Restart" && !started) continue;
            if (round.Status != "Completed" || round.Winner is not (2 or 3) ||
                round.Reason is null or 9 or 15) return false;
            started = true;
        }

        // All official score markers must occur in order and each advance one team.
        var alpha = 0;
        var bravo = 0;
        var previousSequence = 0;
        for (var i = 0; i < candidates.Length; i++)
        {
            var score = scores[i];
            if (score.Sequence <= previousSequence) return false;
            var alphaWon = (candidates[i].Winner == 3) == (i < switchAfter);
            if (alphaWon) alpha++; else bravo++;
            if (score.Alpha != alpha || score.Bravo != bravo) return false;
            previousSequence = score.Sequence;
        }
        if (alpha != finalAlpha || bravo != finalBravo) return false;

        var live = false;
        var complete = false;
        var lastTotal = 0L;
        foreach (var state in states)
        {
            if (state.Alpha < 0 || state.Bravo < 0) return false;
            var total = (long)state.Alpha + state.Bravo;
            if (total < lastTotal || total > expectedRounds) return false;
            lastTotal = total;
            if (total > 0 && (scores[(int)total - 1].Alpha != state.Alpha ||
                              scores[(int)total - 1].Bravo != state.Bravo))
                return false;
            if (state.Phase == "Live" && !complete)
            {
                if (!live && total != 0) return false;
                live = true;
            }
            else if (state.Phase == "MapComplete")
            {
                if (!live || state.Alpha != finalAlpha || state.Bravo != finalBravo) return false;
                complete = true;
            }
            else if (live && state.Phase is ("Warmup" or "Prepared" or "Restarting" or "Idle"))
                return false;
            else if (complete && state.Phase != "Stopped")
                return false;
        }
        return live && complete;
    }
}
