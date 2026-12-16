namespace CorleonMatch.Application.Agent.Operations;
public sealed record ClaimTournamentRunCommand(Guid TournamentId, Guid RunId, Guid ExpectedVersion);
public sealed record ObserveTournamentRunCommand(Guid RunId, string Phase, int MapIndex, int Sequence, int Alpha, int Bravo, string Endpoint);
public sealed record GetTournamentRunQuery(Guid TournamentId);
public sealed record TournamentRunState(Guid Id, Guid TournamentId, string Phase, int MapIndex, int Sequence, int Alpha, int Bravo, string Endpoint, bool Active, string ResultsJson);
