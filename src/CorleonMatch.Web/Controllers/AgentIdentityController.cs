using CorleonMatch.Web.Realtime.Services;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Contracts.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/agent/identity")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AgentIdentityController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    [HttpGet(Name = "GetAgentGameIdentity")]
    [ProducesResponseType<AgentGameIdentity>(200)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<AgentGameIdentity>> Get(CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<AgentGameIdentity?>(new GetGameIdentityQuery(), cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    [HttpPut(Name = "LinkAgentGameIdentity")]
    [ProducesResponseType<AgentGameIdentity>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<AgentGameIdentity>> Link(LinkGameIdentityRequest request, CancellationToken cancellationToken)
    {
        AgentGameIdentityResult result;
        try
        {
            result = await bus.InvokeAsync<AgentGameIdentityResult>(
                new LinkGameIdentityCommand(request.GameId, request.ExpectedGameId), cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" }
            || ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return Problem(statusCode: 409, title: "Game identity linkage conflict.");
        }
        if (result.Outcome == "Linked")
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId is not null) await notifications.IdentityChangedAsync(userId);
        }

        return result.Outcome switch
        {
            "Linked" => Ok(new AgentGameIdentity(result.GameId)),
            "Unauthorized" => Unauthorized(),
            "Invalid" => Problem(statusCode: 400, title: "Invalid LAN game ID."),
            "ActiveTournament" => Problem(statusCode: 409, title: "Game identity cannot change during an ongoing tournament."),
            "Changed" => Problem(statusCode: 409, title: "Game identity has changed. Reload the association."),
            _ => Problem(statusCode: 409, title: "Game identity is already associated with another account.")
        };
    }
}
