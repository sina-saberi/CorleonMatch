using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Realtime.Contracts.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tournaments/{id:guid}/operations")]
public sealed class TournamentOperationsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetTournamentAgentStatus")]
    [ProducesResponseType<RemoteAgentStatus>(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<RemoteAgentStatus>> Status(Guid id, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<RemoteAgentStatus>(new GetRemoteAgentStatus(id), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost(Name = "ExecuteTournamentOperation")]
    [ProducesResponseType<AgentOperationReceipt>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<AgentOperationReceipt>> Execute(Guid id, ExecuteRemoteAgentOperation request, CancellationToken token)
    {
        if (request.TournamentId != id) return BadRequest();
        try { return Ok(await bus.InvokeAsync<AgentOperationReceipt>(request, token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid operation."); }
        catch (TournamentOperationRejectedException error)
        {
            return Problem(statusCode: 409, title: error.Message, extensions: new Dictionary<string, object?> { ["code"] = error.Code });
        }
    }
}
