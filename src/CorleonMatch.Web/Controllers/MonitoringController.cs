using CorleonMatch.Application.Settings.Monitoring;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize(Roles = SystemRoles.Administrator), Route("api/settings/monitoring")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(401), ProducesResponseType(403)]
public sealed class MonitoringController(IMessageBus bus) : ControllerBase
{
    [HttpGet("system", Name = "GetSystemMonitoring")]
    [ProducesResponseType<SystemMonitoring>(200)]
    public async Task<ActionResult<SystemMonitoring>> System(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<SystemMonitoring>(new GetSystemMonitoring(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("storage", Name = "GetStorageUsage")]
    [ProducesResponseType<StorageUsage>(200)]
    public async Task<ActionResult<StorageUsage>> Storage(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<StorageUsage>(new GetStorageUsage(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("storage/files", Name = "GetStorageFiles")]
    [ProducesResponseType<StorageFiles>(200), ProducesResponseType<ProblemDetails>(400)]
    public async Task<ActionResult<StorageFiles>> Files([FromQuery] string category, [FromQuery] string? after, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<StorageFiles>(new GetStorageFiles(category, after), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid storage category or cursor."); }
    }

    [HttpDelete("storage/files", Name = "RemoveStorageFile")]
    [ProducesResponseType(204), ProducesResponseType<ProblemDetails>(400), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Remove(RemoveStorageFile command, CancellationToken token)
    {
        try
        {
            await bus.InvokeAsync(command, token);
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid storage file."); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "The file has changed, is in use, or a backup is running."); }
    }
}
