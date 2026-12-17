using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize(Roles = SystemRoles.Administrator)]
[Route("api/matches/{mapMatchId:guid}/analyses")]
public sealed class MatchAnalysesController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetMatchAnalyses")]
    [ProducesResponseType<IReadOnlyList<AnalysisSummary>>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(400)]
    public async Task<ActionResult<IReadOnlyList<AnalysisSummary>>> List(Guid mapMatchId, CancellationToken token, [FromQuery] int skip = 0)
    {
        try { return Ok(await bus.InvokeAsync<IReadOnlyList<AnalysisSummary>>(new GetMatchAnalyses(mapMatchId, skip), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid offset."); }
    }

    [HttpGet("{revisionId:guid}", Name = "GetMatchAnalysis")]
    [ProducesResponseType<AnalysisDetails>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AnalysisDetails>> Details(Guid mapMatchId, Guid revisionId, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<AnalysisDetails>(new GetMatchAnalysis(mapMatchId, revisionId), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{revisionId:guid}/retry", Name = "RetryMatchAnalysis")]
    [ProducesResponseType<Guid>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Guid>> Retry(Guid mapMatchId, Guid revisionId, RetryMatchAnalysis request, CancellationToken token)
    {
        if (mapMatchId != request.MapMatchId || revisionId != request.RevisionId) return BadRequest();
        try { return Ok(await bus.InvokeAsync<Guid>(request, token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid retry request."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "Analysis changed or is still active. Refresh before retrying."); }
        catch (DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Analysis changed. Repeat the same request ID."); }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        { return Problem(statusCode: 409, title: "Retry already requested. Repeat the same request ID."); }
    }
}
