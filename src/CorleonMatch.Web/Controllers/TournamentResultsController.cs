using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tournaments/{id:guid}/results")]
public sealed class TournamentResultsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetTournamentResults")]
    [ProducesResponseType<TournamentResults>(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<TournamentResults>> Get(Guid id, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TournamentResults>(new GetTournamentResults(id), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
    [HttpPost("reprocess", Name = "ReprocessTournament")]
    [Authorize(Roles = SystemRoles.Administrator)]
    [ProducesResponseType<int>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<int>> Reprocess(Guid id, ReprocessTournament request, CancellationToken token)
    {
        if (id != request.TournamentId) return BadRequest();
        try { return Ok(await bus.InvokeAsync<int>(request, token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" }) { return Conflict(); }
    }
}
