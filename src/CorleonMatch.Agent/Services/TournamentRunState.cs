namespace CorleonMatch.Agent.Services;
public sealed record ServerEvidence(Guid RunId,string Phase,int MapIndex,int Sequence,int Alpha,int Bravo,string Map,bool Recording,bool Paused=false);
