namespace CorleonMatch.Realtime.Contracts.Commands;

public sealed record ClaimTournamentRunCommand(Guid TournamentId, Guid RunId, Guid ExpectedVersion);
public sealed record ObserveTournamentRunCommand(Guid RunId, string Phase, int MapIndex, int Sequence, int Alpha, int Bravo, string Endpoint, IReadOnlyList<SessionPlayerScore>? PlayerScores = null);

public sealed record SessionPlayerScore(string UserId, int Kills, int Deaths);
