using CorleonMatch.Web.Realtime.Services;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
namespace CorleonMatch.Web.Controllers;
[ApiController]
[Authorize]
[Route("api/tournaments")]
public sealed class TournamentAdministrationController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    [HttpGet(Name = "GetTournamentCatalog")]
    [ProducesResponseType<IReadOnlyList<TournamentCatalogItem>>(200)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<IReadOnlyList<TournamentCatalogItem>>> List(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<IReadOnlyList<TournamentCatalogItem>>(new GetTournamentCatalogQuery(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [Authorize]
    [HttpPost(Name = "CreateTournament")]
    [ProducesResponseType<Guid>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<Guid>> Create(CreateTournamentCommand request, CancellationToken token)
    {
        try
        {
            var id = await bus.InvokeAsync<Guid>(request, token);
            await notifications.ChangedAsync(id);
            return Created($"/api/agent/tournaments/{id}", id);
        }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid tournament configuration."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
    [Authorize]
    [HttpPut("{id:guid}", Name = "UpdateTournament")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> Update(Guid id, UpdateTournamentCommand request, CancellationToken token)
    {
        if (id != request.Id) return BadRequest();
        try
        {
            var changed = await bus.InvokeAsync<Guid>(request, token);
            await notifications.ChangedAsync(changed);
            return Ok(changed);
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid configuration."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Tournament changed or is not editable."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Tournament changed."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("players", Name = "GetTournamentPlayerCatalog")]
    [ProducesResponseType<IReadOnlyList<PlayerCatalogItem>>(200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<IReadOnlyList<PlayerCatalogItem>>> Players(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<IReadOnlyList<PlayerCatalogItem>>(new GetPlayerCatalogQuery(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
    [Authorize]
    [HttpPost("{id:guid}/actions", Name = "ApplyTournamentAction")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> Action(Guid id, ApplyTournamentActionCommand request, CancellationToken token)
    {
        if (id != request.Id) return BadRequest();
        try
        {
            var changed = await bus.InvokeAsync<Guid>(request, token);
            if (request.Action is "archive" or "restore") await notifications.SessionVisibilityChangedAsync();
            await notifications.ChangedAsync(changed);
            return Ok(changed);
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid action."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Tournament changed or action is unavailable."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Tournament changed."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }}


