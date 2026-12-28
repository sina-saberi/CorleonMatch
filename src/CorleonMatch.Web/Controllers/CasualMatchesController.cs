using CorleonMatch.Application.CasualMatches;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/matches")]
public sealed class CasualMatchesController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    [HttpGet(Name = "GetCasualMatches")]
    [ProducesResponseType<IReadOnlyList<CasualMatchItem>>(200)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<IReadOnlyList<CasualMatchItem>>> List(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<IReadOnlyList<CasualMatchItem>>(new GetCasualMatchesQuery(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("{id:guid}", Name = "GetCasualMatch")]
    [ProducesResponseType<CasualMatchDetail>(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<CasualMatchDetail>> Detail(Guid id, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<CasualMatchDetail>(new GetCasualMatchQuery(id), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost(Name = "CreateCasualMatch")]
    [ProducesResponseType<Guid>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<Guid>> Create(CreateCasualMatchCommand command, CancellationToken token)
    {
        try
        {
            var id = await bus.InvokeAsync<Guid>(command, token);
            await notifications.ChangedAsync(id);
            return CreatedAtRoute("GetCasualMatch", new { id }, id);
        }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid match configuration."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPut("{id:guid}/roster", Name = "SetCasualMatchRoster")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<Guid>> SetRoster(Guid id, SetCasualMatchRosterCommand command, CancellationToken token)
    {
        if (command.Id != id) return BadRequest();
        try
        {
            await bus.InvokeAsync<Guid>(command, token);
            await notifications.ChangedAsync(id);
            return Ok(id);
        }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid match roster."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Conflict(); }
    }

    [HttpPut("{id:guid}", Name = "UpdateCasualMatch")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> Update(Guid id, UpdateCasualMatchCommand command, CancellationToken token)
    {
        if (command.Id != id) return BadRequest();
        try
        {
            var changed = await bus.InvokeAsync<Guid>(command, token);
            await notifications.ChangedAsync(changed);
            return Ok(changed);
        }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid match configuration."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Match changed or is not editable."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Match changed."); }
    }
}
