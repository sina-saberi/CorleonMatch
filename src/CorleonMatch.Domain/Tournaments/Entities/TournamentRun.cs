using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Domain.Tournaments.Entities;
public sealed class TournamentRun
{
    private TournamentRun() { }
    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public string OwnerUserId { get; private set; } = "";
    public int? ActiveSlot { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public string Phase { get; private set; } = "Starting";
    public string Endpoint { get; private set; } = "";
    public int MapIndex { get; private set; }
    public int Sequence { get; private set; }
    public int Alpha { get; private set; }
    public int Bravo { get; private set; }
    public string ResultsJson { get; private set; } = "[]";
    public DateOnly UpdatedDate { get; private set; }
    public TimeOnly UpdatedTime { get; private set; }
    public static TournamentRun Claim(Guid id, Guid tournamentId, string owner) { var now=DateTime.UtcNow;return new() { Id=id, TournamentId=tournamentId, OwnerUserId=owner, ActiveSlot=1, UpdatedDate=DateOnly.FromDateTime(now),UpdatedTime=TimeOnly.FromDateTime(now) }; }
    public void ConfirmGameAdmission(int mapIndex, SessionKind kind = SessionKind.Tournament)
    {
        if (ActiveSlot != 1 || MapIndex != mapIndex ||
            !(Phase is "Prepared" or "Warmup" || (kind != SessionKind.Tournament && Phase is "Live" or "Paused")))
            throw new InvalidOperationException("Game admission requires warmup.");
        var now = DateTime.UtcNow;
        UpdatedDate = DateOnly.FromDateTime(now);
        UpdatedTime = TimeOnly.FromDateTime(now);
        Version = Guid.NewGuid();
    }
    public void ReleaseForAbort()
    {
        if (ActiveSlot is null) return;
        ActiveSlot = null;
        Endpoint = "";
        Phase = "Stopped";
        var now = DateTime.UtcNow;
        UpdatedDate = DateOnly.FromDateTime(now);
        UpdatedTime = TimeOnly.FromDateTime(now);
        Version = Guid.NewGuid();
    }

    public void Observe(string phase, int mapIndex, int sequence, int alpha, int bravo, string endpoint, string resultsJson)
    {
        if (sequence <= Sequence) throw new InvalidOperationException("Observation is stale.");
        if (phase is not ("Prepared" or "Warmup" or "Live" or "Paused" or "Resetting" or "MapComplete" or "Interrupted" or "Stopped" or "Completed")) throw new ArgumentException("Invalid phase.");
        if (mapIndex < MapIndex || mapIndex > MapIndex+1 || alpha < 0 || bravo < 0 || alpha+bravo>60) throw new ArgumentException("Invalid result.");
        var resetCompleted = Phase == "Resetting" && phase is "Warmup" or "Prepared" && mapIndex == MapIndex && alpha == 0 && bravo == 0;
        if (phase == "Resetting" && (Phase is not ("Warmup" or "Live" or "Paused") ||
            mapIndex != MapIndex || endpoint.Length != 0))
            throw new InvalidOperationException("Only the current playable map may be reset.");
        if (Phase == "Resetting" && !resetCompleted && phase != "Stopped")
            throw new InvalidOperationException("Finish the current map reset before continuing.");
        if (mapIndex == MapIndex && (alpha < Alpha || bravo < Bravo) && !resetCompleted &&
            !(Phase == "Resetting" && phase == "Stopped"))
            throw new InvalidOperationException("Official score cannot regress.");
        Phase=phase; MapIndex=mapIndex; Sequence=sequence; Alpha=alpha; Bravo=bravo; Endpoint=endpoint; ResultsJson=resultsJson;
        if (phase is "Stopped" or "Completed") { ActiveSlot=null; Endpoint=""; }
        var now=DateTime.UtcNow; UpdatedDate=DateOnly.FromDateTime(now); UpdatedTime=TimeOnly.FromDateTime(now); Version=Guid.NewGuid();
    }
}
