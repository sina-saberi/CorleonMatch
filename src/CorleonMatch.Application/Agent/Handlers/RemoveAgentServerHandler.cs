using CorleonMatch.Application.Agent.Commands;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Authentication.Interfaces;

namespace CorleonMatch.Application.Agent.Handlers;

public static class RemoveAgentServerHandler
{
    public static async Task<bool> Handle(RemoveAgentServerCommand command, IAuthenticationService authentication, IAgentServerRegistry registry)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return false;
        registry.Remove(command.TournamentId, user.Id, command.InstanceId);
        return true;
    }
}