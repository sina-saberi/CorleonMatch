namespace CorleonMatch.Agent.Tournaments;
/// <summary>Represents tournament run state.</summary>
public sealed record ServerEvidence(Guid RunId,string Phase,int MapIndex,int Sequence,int Alpha,int Bravo,string Map,bool Recording,bool Paused=false,
    int? SnapshotTick=null,int? RoundSerial=null,int? PlayerCount=null,bool? HalftimeComplete=null,int? AbsenceCount=null);
