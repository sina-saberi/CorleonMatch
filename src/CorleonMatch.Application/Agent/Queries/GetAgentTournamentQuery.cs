namespace CorleonMatch.Application.Agent.Queries;

public sealed record GetAgentTournamentQuery(Guid Id, bool UseGameNames = false);
