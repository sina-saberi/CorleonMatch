using CorleonMatch.Application.Agent.Commands;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Agent.Queries;
using CorleonMatch.Contracts.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/agent/tournaments/{id:guid}/server")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AgentServerController(IMessageBus bus) : ControllerBase
{
    [HttpPut(Name = "RegisterAgentServer")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Register(Guid id, RegisterAgentServerRequest request, CancellationToken token)
    {
        var result = await bus.InvokeAsync<string>(
            new RegisterAgentServerCommand(
                id,
                request.Version,
                request.InstanceId,
                request.Address,
                request.Port,
                request.Password,
                request.ObservedGameIds,
                request.ObservedSides
            ),
            token
        );

        return result switch
        {
            "Registered" => NoContent(),
            "Unauthorized" => Unauthorized(),
            "Forbidden" => Forbid(),
            "NotFound" => NotFound(),
            "Invalid" => BadRequest(),
            _ => Conflict()
        };
    }

    [HttpDelete("{instanceId:guid}", Name = "RemoveAgentServer")]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Remove(Guid id, Guid instanceId, CancellationToken token) =>
        await bus.InvokeAsync<bool>(new RemoveAgentServerCommand(id, instanceId), token) ? NoContent() : Unauthorized();

    [HttpGet("connection", Name = "GetAgentServerConnection")]
    [ProducesResponseType<AgentServerConnection>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<AgentServerConnection>> Connection(Guid id, CancellationToken token)
    {
        var result = await bus.InvokeAsync<AgentServerConnection?>(new GetAgentServerConnectionQuery(id), token);
        return result is null ? NotFound() : Ok(result);
    }
}