using CorleonMatch.Application.Tournaments;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize(Roles = SystemRoles.Administrator), Route("api/settings/archive")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SessionArchiveController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetArchivedSessions")]
    [ProducesResponseType<ArchivedSessionPage>(200)]
    [ProducesResponseType<ProblemDetails>(400), ProducesResponseType(401), ProducesResponseType(403)]
    public async Task<ActionResult<ArchivedSessionPage>> List(CancellationToken token, [FromQuery] int skip = 0)
    {
        try { return Ok(await bus.InvokeAsync<ArchivedSessionPage>(new GetArchivedSessions(skip), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentOutOfRangeException) { return Problem(statusCode: 400, title: "Invalid offset."); }
    }
}
