using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize(Roles = SystemRoles.Administrator)]
[Route("api/settings/audit-logs")]
public sealed class AuditLogsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetAuditLogs")]
    [ProducesResponseType<AuditLogPage>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    public async Task<ActionResult<AuditLogPage>> Get([FromQuery] GetAuditLogsQuery query, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<AuditLogPage>(query, token)); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid audit filters."); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
