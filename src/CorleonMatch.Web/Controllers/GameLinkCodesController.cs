using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/game-link-codes")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GameLinkCodesController(IMessageBus bus, TournamentNotifications notifications) : ControllerBase
{
    [HttpPost(Name = "CreateGameLinkCode")]
    [ProducesResponseType<GameLinkCodeReceipt>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<GameLinkCodeReceipt>> Create(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<GameLinkCodeReceipt>(new CreateGameLinkCode(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
        catch (System.Data.Common.DbException) { return Conflict(); }
    }

    [HttpPost("/api/agent/runs/{runId:guid}/game-link-code", Name = "RedeemGameLinkCode")]
    [RequestSizeLimit(4096)]
    [ProducesResponseType<GameAdmissionResult>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<GameAdmissionResult>> Redeem(Guid runId, RedeemGameLinkCode request, CancellationToken token)
    {
        if (runId != request.RunId) return BadRequest();
        try
        {
            var result = await bus.InvokeAsync<GameAdmissionResult>(request, token);
            if (result.Linked)
            {
                await notifications.IdentityChangedAsync(result.UserId!);
                await notifications.ChangedAsync(result.TournamentId!.Value);
            }
            return Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
        catch (System.Data.Common.DbException) { return Conflict(); }
    }
}
