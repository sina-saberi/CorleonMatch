using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tournaments/{id:guid}/operations")]
public sealed class TournamentOperationsController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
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
        try
        {
            var receipt = await bus.InvokeAsync<AgentOperationReceipt>(request, token);
            if (request.Action == "abort" && receipt.Succeeded) await notifications.ChangedAsync(id, operational: true);
            return Ok(receipt);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid operation."); }
        catch (DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Match changed. Refresh and retry."); }
        catch (TournamentOperationRejectedException error)
        {
            return Problem(statusCode: 409, title: error.Message, extensions: new Dictionary<string, object?> { ["code"] = error.Code });
        }
    }
}
