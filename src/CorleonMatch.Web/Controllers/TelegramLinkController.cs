using CorleonMatch.Application.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/players/me/telegram")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TelegramLinkController(IMessageBus bus) : ControllerBase
{
    [HttpPost(Name = "BeginTelegramLink")]
    [ProducesResponseType<TelegramLinkReceipt>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<TelegramLinkReceipt>> Begin(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TelegramLinkReceipt>(new BeginTelegramLink(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
    }

    [HttpDelete(Name = "UnlinkTelegram")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Unlink(CancellationToken token)
    {
        try { await bus.InvokeAsync(new UnlinkTelegram(), token); return NoContent(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (DbUpdateException) { return Conflict(); }
    }
}
