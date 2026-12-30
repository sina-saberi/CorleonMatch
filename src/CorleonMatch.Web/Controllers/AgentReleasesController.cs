using CorleonMatch.Application.Agent.Releases;
using CorleonMatch.Domain.Identity.Constants;
using CorleonMatch.Realtime.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/agent/releases"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AgentReleasesController(IMessageBus bus) : ControllerBase
{
    [HttpGet("latest", Name = "GetLatestAgentRelease")]
    [ProducesResponseType<AgentReleaseCatalog>(200)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<AgentReleaseCatalog>> Latest(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<AgentReleaseCatalog>(new GetAgentRelease(), token)); }
        catch (UnauthorizedAccessException) { return Unauthorized(); }
    }

    [HttpGet("download", Name = "DownloadLatestAgentRelease")]
    [Produces("application/octet-stream")]
    [ProducesResponseType(200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Download(CancellationToken token)
    {
        AgentReleaseDownload? download;
        try { download = (await bus.InvokeAsync<AgentReleaseDownloadResult>(new DownloadAgentRelease(), token)).Download; }
        catch (UnauthorizedAccessException) { return Unauthorized(); }
        if (download is null) return NotFound();
        Response.RegisterForDispose(download);
        Response.Headers.CacheControl = "no-store";
        return File(download.Content, "application/octet-stream", "CorleonMatch-Agent.exe");
    }

    [HttpGet("uploads/{version}/{sha256}", Name = "GetAgentReleaseUpload"), Authorize(Roles = SystemRoles.Administrator)]
    [ProducesResponseType<AgentReleaseUploadProgress>(200)]
    [ProducesResponseType<ProblemDetails>(400), ProducesResponseType(401), ProducesResponseType(403)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<AgentReleaseUploadProgress>> Progress(string version, string sha256, [FromQuery] long bytes,
        CancellationToken token) => UploadAsync(new GetAgentReleaseUpload(version, sha256, bytes), token);

    [HttpPut("uploads/{version}/{sha256}", Name = "StoreAgentReleaseChunk"), Authorize(Roles = SystemRoles.Administrator)]
    [RequestSizeLimit(AgentReleaseHandler.ChunkBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = AgentReleaseHandler.ChunkBytes)]
    [ProducesResponseType<AgentReleaseUploadProgress>(200)]
    [ProducesResponseType<ProblemDetails>(400), ProducesResponseType(401), ProducesResponseType(403)]
    [ProducesResponseType<ProblemDetails>(409), ProducesResponseType(413)]
    public async Task<ActionResult<AgentReleaseUploadProgress>> Store(string version, string sha256,
        [FromForm] long bytes, [FromForm] long offset, IFormFile file, CancellationToken token)
    {
        await using var content = file.OpenReadStream();
        return await UploadAsync(new StoreAgentReleaseChunk(version, sha256, bytes, offset, file.Length, content), token);
    }

    private async Task<ActionResult<AgentReleaseUploadProgress>> UploadAsync(object request, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<AgentReleaseUploadProgress>(request, token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid Agent release or chunk."); }
        catch (AgentReleaseConflictException) { return Problem(statusCode: 409, title: "Release version must increase."); }
    }

    [HttpPost(Name = "PublishAgentRelease"), Authorize(Roles = SystemRoles.Administrator)]
    [RequestSizeLimit(AgentReleaseHandler.MaxBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = AgentReleaseHandler.MaxBytes)]
    [ProducesResponseType<AgentRelease>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<AgentRelease>> Publish([FromForm] string version, IFormFile file, CancellationToken token)
    {
        if (!string.Equals(Path.GetExtension(file.FileName), ".exe", StringComparison.OrdinalIgnoreCase))
            return Problem(statusCode: 400, title: "Invalid Agent release.");
        await using var content = file.OpenReadStream();
        try { return Ok(await bus.InvokeAsync<AgentRelease>(new PublishAgentRelease(version, content, file.Length), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid Agent release."); }
        catch (AgentReleaseConflictException) { return Problem(statusCode: 409, title: "Release version must increase."); }
    }
}
