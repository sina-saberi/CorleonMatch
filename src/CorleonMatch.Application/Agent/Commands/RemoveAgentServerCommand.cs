namespace CorleonMatch.Application.Agent.Commands;

public sealed record RemoveAgentServerCommand(Guid TournamentId, Guid InstanceId);