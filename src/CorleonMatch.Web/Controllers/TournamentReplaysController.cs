using CorleonMatch.Application.Matches.Replays;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/tournaments/{tournamentId:guid}/replays")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TournamentReplaysController(IMessageBus bus) : ControllerBase
{
    [HttpGet("assets/{name}.glb", Name = "DownloadTournamentReplayAsset")]
    [Produces("application/octet-stream")]
    [ProducesResponseType(200), ProducesResponseType(304)]
    [ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<IActionResult> Asset(Guid tournamentId, string name, CancellationToken token)
    {
        TournamentReplayAssetResult result;
        try { result = await bus.InvokeAsync<TournamentReplayAssetResult>(new GetTournamentReplayAssetQuery(tournamentId, name), token); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        if (result.Asset is not { } asset) return NotFound();
        Response.Headers.CacheControl = "private, no-cache, must-revalidate";
        return File(asset.Content, "application/octet-stream", lastModified: null,
            entityTag: new EntityTagHeaderValue($"\"{asset.Version}\"", isWeak: true));
    }

    [HttpGet(Name = "GetTournamentReplays")]
    [ProducesResponseType<TournamentReplayCatalog>(200)]
    [ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<TournamentReplayCatalog>> List(Guid tournamentId, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TournamentReplayCatalog>(new GetTournamentReplaysQuery(tournamentId), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet("{captureId:guid}/demo", Name = "DownloadTournamentReplay")]
    [Produces("application/octet-stream")]
    [ProducesResponseType(200)]
    [ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<IActionResult> Download(Guid tournamentId, Guid captureId, CancellationToken token)
    {
        TournamentReplayDownloadResult result;
        try { result = await bus.InvokeAsync<TournamentReplayDownloadResult>(new DownloadTournamentReplayQuery(tournamentId, captureId), token); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        if (result.Download is null) return NotFound();
        Response.RegisterForDispose(result.Download);
        Response.ContentLength = result.Bytes;
        Response.Headers.CacheControl = "no-store";
        return File(result.Download.Content, "application/octet-stream", $"{captureId:N}.dem");
    }
}
