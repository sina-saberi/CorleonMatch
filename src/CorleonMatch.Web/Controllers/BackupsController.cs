using CorleonMatch.Application.Settings.Monitoring;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize(Roles = SystemRoles.Administrator), Route("api/settings/monitoring/backups")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(401), ProducesResponseType(403)]
public sealed class BackupsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetMonitoringBackups")]
    [ProducesResponseType<BackupCatalog>(200)]
    public async Task<ActionResult<BackupCatalog>> List(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<BackupCatalog>(new GetBackups(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost(Name = "RequestMonitoringBackup")]
    [ProducesResponseType<BackupCatalog>(202), ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<BackupCatalog>> Create(CancellationToken token)
    {
        try { return Accepted(await bus.InvokeAsync<BackupCatalog>(new RequestBackup(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException) { return Problem(statusCode: 409, title: "A backup is already queued or running."); }
    }

    [HttpGet("{id:guid}", Name = "DownloadMonitoringBackup")]
    [Produces("application/zip")]
    [ProducesResponseType(200), ProducesResponseType(206), ProducesResponseType(404)]
    public async Task<IActionResult> Download(Guid id, CancellationToken token)
    {
        try
        {
            var result = await bus.InvokeAsync<BackupDownloadResult>(new DownloadBackup(id), token);
            return result.Download is { } download ? File(download.Content, "application/zip", download.Name, enableRangeProcessing: true) : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{id:guid}", Name = "RemoveMonitoringBackup")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Remove(Guid id, CancellationToken token)
    {
        try
        {
            await bus.InvokeAsync(new RemoveBackup(id), token);
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
