namespace CorleonMatch.Realtime.Contracts.Models;

public sealed record TournamentRunState(Guid Id, Guid TournamentId, string Phase, int MapIndex, int Sequence, int Alpha, int Bravo, string Endpoint, bool Active, string ResultsJson);
