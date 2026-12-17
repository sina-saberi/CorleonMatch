using CorleonMatch.Application.Matches.Results;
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
}
