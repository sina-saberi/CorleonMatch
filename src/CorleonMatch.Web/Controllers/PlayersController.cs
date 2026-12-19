using CorleonMatch.Application.Players.Commands;
using CorleonMatch.Application.Players.Models;
using CorleonMatch.Application.Players.Queries;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/players")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlayersController(IMessageBus bus) : ControllerBase
{
    [HttpGet("{id}", Name = "GetPlayerProfile")]
    [ProducesResponseType<PlayerProfile>(200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<PlayerProfile>> Get(string id, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<PlayerProfile>(new GetPlayerProfileQuery(id), token)); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost(Name = "CreatePlayer")]
    [Authorize(Roles = SystemRoles.Administrator)]
    [ProducesResponseType<PlayerPasswordReceipt>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<PlayerPasswordReceipt>> Create(CreatePlayerCommand command, CancellationToken token)
    {
        try { var result = await bus.InvokeAsync<PlayerPasswordReceipt>(command, token); return CreatedAtAction(nameof(Get), new { id = result.Id }, result); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid account details."); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPut("{id}", Name = "UpdatePlayer")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(string id, UpdatePlayerCommand command, CancellationToken token)
    {
        if (id != command.Id) return BadRequest();
        try { await bus.InvokeAsync(command, token); return NoContent(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid account details."); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("{id}/reset-password", Name = "ResetPlayerPassword")]
    [Authorize(Roles = SystemRoles.Administrator)]
    [ProducesResponseType<PlayerPasswordReceipt>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<PlayerPasswordReceipt>> Reset(string id, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<PlayerPasswordReceipt>(new ResetPlayerPasswordCommand(id), token)); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{id}", Name = "DeletePlayer")]
    [Authorize(Roles = SystemRoles.Administrator)]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Delete(string id, CancellationToken token)
    {
        try { await bus.InvokeAsync(new DeletePlayerCommand(id), token); return NoContent(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Player cannot be deleted while referenced."); }
        catch (DbUpdateException) { return Problem(statusCode: 409, title: "Player cannot be deleted while referenced."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
