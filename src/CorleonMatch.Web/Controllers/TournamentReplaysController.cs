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
    [ProducesResponseType(200), ProducesResponseType(206), ProducesResponseType(304), ProducesResponseType(416)]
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
            entityTag: new EntityTagHeaderValue($"\"{asset.Version}\"", isWeak: true), enableRangeProcessing: true);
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
    [ProducesResponseType(200), ProducesResponseType(206), ProducesResponseType(416)]
    [ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<IActionResult> Download(Guid tournamentId, Guid captureId, CancellationToken token)
    {
        TournamentReplayDownloadResult result;
        ReplayByteRangeRequest? range = null;
        if (Request.Headers.ContainsKey(HeaderNames.Range))
        {
            RangeHeaderValue.TryParse(Request.Headers.Range.ToString(), out var parsed);
            var item = parsed?.Ranges.Count == 1 && parsed.Unit.Equals("bytes", StringComparison.OrdinalIgnoreCase)
                ? parsed.Ranges.Single() : null;
            range = item is null ? new(-1, -1) : new(item.From, item.To);
        }
        string? expectedSha256 = null;
        if (Request.Headers.ContainsKey(HeaderNames.IfRange))
            expectedSha256 = EntityTagHeaderValue.TryParse(Request.Headers.IfRange.ToString(), out var validator) && !validator.IsWeak
                ? validator.Tag.ToString().Trim('"') : "";
        try { result = await bus.InvokeAsync<TournamentReplayDownloadResult>(new DownloadTournamentReplayQuery(tournamentId, captureId, range, expectedSha256), token); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        Response.Headers.AcceptRanges = "bytes";
        if (result.RangeUnsatisfiable)
        {
            Response.Headers.ContentRange = $"bytes */{result.Bytes}";
            return StatusCode(StatusCodes.Status416RangeNotSatisfiable);
        }
        if (result.Download is null) return NotFound();
        Response.RegisterForDispose(result.Download);
        Response.Headers.ETag = $"\"{result.Sha256}\"";
        Response.ContentLength = result.Range?.Length ?? result.Bytes;
        if (result.Range is { } selected)
        {
            Response.StatusCode = StatusCodes.Status206PartialContent;
            Response.Headers.ContentRange = $"bytes {selected.Start}-{selected.End}/{result.Bytes}";
        }
        Response.Headers.CacheControl = "no-store";
        return File(result.Download.Content, "application/octet-stream", $"{captureId:N}.dem");
    }
}
