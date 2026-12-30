using CorleonMatch.Application.Matches.Replays;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize(Roles = SystemRoles.Administrator), Route("api/settings/replay-assets")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReplayAssetsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "ListReplayAssets")]
    [ProducesResponseType<ReplayAssetCatalog>(200)]
    [ProducesResponseType(401), ProducesResponseType(403)]
    public async Task<ActionResult<ReplayAssetCatalog>> List(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<ReplayAssetCatalog>(new ListReplayAssets(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("{name}/uploads/{sha256}", Name = "GetReplayAssetUpload")]
    [ProducesResponseType<ReplayAssetUploadProgress>(200)]
    [ProducesResponseType<ProblemDetails>(400), ProducesResponseType(401), ProducesResponseType(403)]
    public async Task<ActionResult<ReplayAssetUploadProgress>> Progress(string name, string sha256, [FromQuery] long bytes,
        CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<ReplayAssetUploadProgress>(new GetReplayAssetUpload(name, sha256, bytes), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid replay asset metadata."); }
    }

    [HttpPut("{name}/uploads/{sha256}", Name = "StoreReplayAssetChunk")]
    [RequestSizeLimit(ReplayAssetUploadHandler.ChunkBytes + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = ReplayAssetUploadHandler.ChunkBytes)]
    [ProducesResponseType<ReplayAssetUploadProgress>(200)]
    [ProducesResponseType<ProblemDetails>(400), ProducesResponseType(401), ProducesResponseType(403)]
    [ProducesResponseType(413)]
    public async Task<ActionResult<ReplayAssetUploadProgress>> Store(string name, string sha256,
        [FromForm] long bytes, [FromForm] long offset, IFormFile file, CancellationToken token)
    {
        await using var content = file.OpenReadStream();
        try
        {
            return Ok(await bus.InvokeAsync<ReplayAssetUploadProgress>(
                new StoreReplayAssetChunk(name, sha256, bytes, offset, file.Length, content), token));
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid replay asset or chunk."); }
    }
}
