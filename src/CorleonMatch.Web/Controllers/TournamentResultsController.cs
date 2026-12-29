using CorleonMatch.Application.Matches.Results;
using CorleonMatch.Application.Matches.Administration;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;
using CorleonMatch.Web.Realtime.Services;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/tournaments/{id:guid}/results")]
public sealed class TournamentResultsController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    /// <summary>Enemy kill or death density in official rounds. Omit player to include everyone.</summary>
    [HttpGet("map-heatmap", Name = "GetTournamentMapHeatmap")]
    [ProducesResponseType<MapHeatmapReport>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<MapHeatmapReport>> MapHeatmap(Guid id, [FromQuery] Guid? mapId,
        [FromQuery] string? team, [FromQuery] string? player, [FromQuery] string? side,
        [FromQuery] string mode = "Kills", CancellationToken token = default)
    {
        try { return Ok(await bus.InvokeAsync<MapHeatmapReport>(new GetTournamentMapHeatmap(id, mapId, team, player, side, mode), token)); }
        catch (ArgumentException) { return BadRequest(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    /// <summary>Returns official opening events; participant filters address the chosen killer/victim role.</summary>
    [HttpGet("opening-duels", Name = "GetTournamentOpeningDuels")]
    [ProducesResponseType<OpeningDuelReport>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<OpeningDuelReport>> OpeningDuels(Guid id, [FromQuery] Guid? mapId,
        [FromQuery] string? team, [FromQuery] string? player, [FromQuery] string? side,
        [FromQuery] string role = "Killer", CancellationToken token = default)
    {
        try { return Ok(await bus.InvokeAsync<OpeningDuelReport>(new GetTournamentOpeningDuels(id, mapId, team, player, side, role), token)); }
        catch (ArgumentException) { return BadRequest(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    /// <summary>Returns recorded enemy hit and effective HP distributions for the selected tournament scope.</summary>
    [HttpGet("body-heatmap", Name = "GetTournamentBodyHeatmap")]
    [ProducesResponseType<BodyHeatmapReport>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<BodyHeatmapReport>> BodyHeatmap(Guid id, [FromQuery] Guid? mapId,
        [FromQuery] string? team, [FromQuery] string? player, [FromQuery] string? weapon, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<BodyHeatmapReport>(new GetTournamentBodyHeatmap(id, mapId, team, player, weapon), token)); }
        catch (ArgumentException) { return BadRequest(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet(Name = "GetTournamentResults")]
    [ProducesResponseType<TournamentResults>(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<TournamentResults>> Get(Guid id, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TournamentResults>(new GetTournamentResults(id), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
    [HttpPost("reprocess", Name = "ReprocessTournament")]
    [Authorize]
    [ProducesResponseType<int>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<int>> Reprocess(Guid id, ReprocessTournament request, CancellationToken token)
    {
        if (id != request.TournamentId) return BadRequest();
        try
        {
            var count = await bus.InvokeAsync<int>(request, token);
            await notifications.ChangedAsync(id, operational: true);
            return Ok(count);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" }) { return Conflict(); }
    }
}
