using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/agent/tournaments")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AgentTournamentController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetAgentTournaments")]
    [ProducesResponseType<IReadOnlyList<AgentTournamentSummary>>(200)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<IReadOnlyList<AgentTournamentSummary>>> List(CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<IReadOnlyList<AgentTournamentSummary>?>(new GetAgentTournamentsQuery(), cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    [HttpGet("{id:guid}", Name = "GetAgentTournament")]
    [ProducesResponseType<AgentTournamentDetail>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<AgentTournamentDetail>> Get(Guid id, CancellationToken cancellationToken, [FromQuery] bool useGameNames = false)
    {
        var result = await bus.InvokeAsync<AgentTournamentDetail?>(new GetAgentTournamentQuery(id, useGameNames), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }
}
