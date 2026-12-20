using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize(Roles = SystemRoles.Administrator), Route("api/settings/telegram")]
public sealed class TelegramSettingsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetTelegramSettings")]
    [ProducesResponseType<TelegramSettingsView>(200)]
    public async Task<ActionResult<TelegramSettingsView>> Get(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TelegramSettingsView>(new GetTelegramSettings(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPut(Name = "SaveTelegramSettings")]
    [ProducesResponseType<TelegramSettingsView>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<TelegramSettingsView>> Save(TelegramSettingsRequest request, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TelegramSettingsView>(new SaveTelegramSettings(request), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException) { return Problem(statusCode: 400, title: "Invalid Telegram settings."); }
        catch (InvalidOperationException) { return Problem(statusCode: 400, title: "Incomplete Telegram configuration."); }
        catch (DbUpdateException) { return Conflict(); }
    }

    [HttpPost("test-connection", Name = "TestTelegramConnection")]
    [ProducesResponseType<TelegramTestResult>(200)]
    public Task<ActionResult<TelegramTestResult>> TestConnection(CancellationToken token) => Test(false, token);

    [HttpPost("test-message", Name = "SendTelegramTestMessage")]
    [ProducesResponseType<TelegramTestResult>(200)]
    public Task<ActionResult<TelegramTestResult>> TestMessage(CancellationToken token) => Test(true, token);

    private async Task<ActionResult<TelegramTestResult>> Test(bool sendMessage, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<TelegramTestResult>(new TestTelegramSettings(sendMessage), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
