using System.Security.Cryptography;
using System.Text.Encodings.Web;
using CorleonMatch.Application.Agent.Operations;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/agent/runs/{runId:guid}/game-admission")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GameAdmissionController(IMessageBus bus) : ControllerBase
{
    [HttpPost(Name = "CreateGameAdmissionTicket")]
    [ProducesResponseType<GameAdmissionReceipt>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<GameAdmissionReceipt>> Create(Guid runId, CreateGameAdmissionTicket request, CancellationToken token)
    {
        if (runId != request.RunId) return BadRequest();
        try { return Ok(await bus.InvokeAsync<GameAdmissionReceipt>(request, token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
    }
}

[AllowAnonymous, Route("game-link"), ApiExplorerSettings(IgnoreApi = true)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GameAdmissionFormController(IMessageBus bus, IAntiforgery antiforgery, TournamentNotifications notifications) : Controller
{
    [HttpGet]
    public IActionResult Get() => Render();

    [HttpPost]
    [RequestSizeLimit(8192)]
    public async Task<IActionResult> Complete([FromForm] string? ticket, [FromForm] string? userName, [FromForm] string? password, CancellationToken token)
    {
        var result = new GameAdmissionResult(false);
        if (ticket is { Length: 48 } && ticket.All(char.IsAsciiHexDigit) && userName is not null && password is not null)
        {
            try { result = await bus.InvokeAsync<GameAdmissionResult>(new CompleteGameAdmission(ticket, userName, password), token); }
            catch (DbUpdateException) { }
            catch (InvalidOperationException) { }
            catch (System.Data.Common.DbException) { }
        }
        if (!result.Linked) return Render(ticket, "Unable to link this account. Check your credentials and eligibility, or request a new panel.");
        await notifications.IdentityChangedAsync(result.UserId!);
        await notifications.ChangedAsync(result.TournamentId!.Value);
        return Render(message: "Account linked. Close this window and return to the game.", completed: true);
    }

    [HttpGet("cancel")]
    public IActionResult Cancel() => Render(message: "Linking cancelled. Close this window to remain a spectator.", completed: true);

    private IActionResult Render(string? ticket = null, string? message = null, bool completed = false)
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18));
        Response.Headers.ContentSecurityPolicy = $"default-src 'none'; script-src 'nonce-{nonce}'; form-action 'self'; base-uri 'none'";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var encode = HtmlEncoder.Default;
        var heading = "CorleonMatch account linking";
        var notice = message is null ? "" : $"<p role=\"status\">{encode.Encode(message)}</p>";
        if (completed) return Content($"<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><title>{heading}</title><h1>{heading}</h1>{notice}</html>", "text/html");
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        var safeTicket = ticket is { Length: 48 } && ticket.All(char.IsAsciiHexDigit) ? ticket : "";
        var html = $$"""
            <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{{heading}}</title></head><body>
            <h1>{{heading}}</h1><p>Sign in with your CorleonMatch account to join your assigned team.</p>{{notice}}
            <form method="post" action="/game-link" autocomplete="off">
              <input type="hidden" name="{{encode.Encode(tokens.FormFieldName)}}" value="{{encode.Encode(tokens.RequestToken!)}}">
              <input type="hidden" name="ticket" id="ticket" value="{{safeTicket}}">
              <p><label for="username">Username</label><br><input id="username" name="userName" required maxlength="256" autocomplete="username"></p>
              <p><label for="password">Password</label><br><input id="password" name="password" type="password" required maxlength="256" autocomplete="off"></p>
              <p><button type="submit" id="submit">Link account</button> <a href="/game-link/cancel">Cancel</a></p>
            </form>
            <script nonce="{{nonce}}">
            (function() {
              var ticket = document.getElementById('ticket');
              if (!ticket.value) ticket.value = window.location.hash.substring(1);
              if (!/^[a-f0-9]{48}$/.test(ticket.value)) document.getElementById('submit').disabled = true;
              if (window.history && window.history.replaceState) window.history.replaceState(null, '', '/game-link');
            })();
            </script></body></html>
            """;
        return Content(html, "text/html");
    }
}
