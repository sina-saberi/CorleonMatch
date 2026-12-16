using CorleonMatch.Application.Agent.DemoUploads;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/agent/runs/{runId:guid}/maps/{mapIndex:int}")]
public sealed class AgentDemosController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    [HttpPost("demo", Name = "UploadAgentDemo")]
    [RequestSizeLimit(DemoUploadHandler.MaxBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = DemoUploadHandler.MaxBytes)]
    [ProducesResponseType<DemoUploadReceipt>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<DemoUploadReceipt>> Upload(Guid runId, int mapIndex, [FromForm] string sha256,
        IFormFile file, CancellationToken token) => StoreAsync(runId, mapIndex, sha256, file, null, token);

    [HttpPost("evidence/{artifactName}", Name = "UploadAgentEvidence")]
    [RequestSizeLimit(DemoUploadHandler.MaxLogBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = DemoUploadHandler.MaxLogBytes)]
    [ProducesResponseType<DemoUploadReceipt>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<DemoUploadReceipt>> UploadEvidence(Guid runId, int mapIndex, string artifactName,
        [FromForm] string sha256, IFormFile file, CancellationToken token) => StoreAsync(runId, mapIndex, sha256, file, artifactName, token);

    private async Task<ActionResult<DemoUploadReceipt>> StoreAsync(Guid runId, int mapIndex, string sha256,
        IFormFile file, string? artifactName, CancellationToken token)
    {
        try
        {
            await using var stream = file.OpenReadStream();
            var receipt = await bus.InvokeAsync<DemoUploadReceipt>(new UploadDemoCommand(runId, mapIndex, sha256, file.Length, stream, artifactName), token);
            if (!receipt.AlreadyStored) await notifications.ChangedAsync(receipt.TournamentId, operational: true, catalog: false);
            return Ok(receipt);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException e) { return Problem(statusCode: 400, title: e.Message); }
        catch (InvalidOperationException e) { return Problem(statusCode: 409, title: e.Message); }
    }
}
