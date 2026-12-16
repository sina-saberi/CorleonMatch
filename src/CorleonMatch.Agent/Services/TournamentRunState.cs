namespace CorleonMatch.Agent.Services;
public sealed record TournamentRunState(Guid Id,Guid TournamentId,string Phase,int MapIndex,int Sequence,int Alpha,int Bravo,string Endpoint,bool Active,string ResultsJson);
public sealed record ServerEvidence(Guid RunId,string Phase,int MapIndex,int Sequence,int Alpha,int Bravo,string Map,bool Recording,bool Paused=false);
