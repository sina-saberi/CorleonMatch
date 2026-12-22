using CorleonMatch.Web.Realtime.Services;
using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tournaments/{id:guid}/participants")]
public sealed class TournamentParticipantsController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    [HttpPost("me", Name = "ChangeMyParticipation")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> ChangeMine(Guid id, ChangeMyParticipationCommand request, CancellationToken token)
    {
        if (id != request.Id) return BadRequest();
        try { var changed = await bus.InvokeAsync<Guid>(request, token); await notifications.ChangedAsync(changed); return Ok(changed); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid participation action."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Tournament changed or participation is unavailable."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Tournament changed."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [Authorize]
    [HttpPost("bots", Name = "RegisterTournamentBots")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> RegisterBots(Guid id, RegisterTournamentBotsCommand request, CancellationToken token)
    {
        if (id != request.Id) return BadRequest();
        try { var changed = await bus.InvokeAsync<Guid>(request, token); await notifications.ChangedAsync(changed); return Ok(changed); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid bot selection."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Tournament changed or has no available slots."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Tournament changed."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("players", Name = "RegisterTournamentPlayers")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> RegisterPlayers(Guid id, RegisterTournamentPlayersCommand request, CancellationToken token)
    {
        if (id != request.Id) return BadRequest();
        try { var changed = await bus.InvokeAsync<Guid>(request, token); await notifications.ChangedAsync(changed); return Ok(changed); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid player selection."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Tournament changed or has no available slots."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Tournament changed."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [Authorize]
    [HttpPost("withdraw", Name = "WithdrawTournamentParticipant")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> Withdraw(Guid id, WithdrawTournamentParticipantCommand request, CancellationToken token)
    {
        if (id != request.Id) return BadRequest();
        try { var changed = await bus.InvokeAsync<Guid>(request, token); await notifications.ChangedAsync(changed); return Ok(changed); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid participant."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Tournament changed or withdrawal is unavailable."); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Tournament changed."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
