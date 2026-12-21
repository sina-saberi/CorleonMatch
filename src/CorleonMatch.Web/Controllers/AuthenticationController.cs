using CorleonMatch.Contracts.Authentication;
using CorleonMatch.Application.Authentication.Commands;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Authentication.Queries;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthenticationController(IMessageBus bus, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf", Name = "GetCsrfToken")]
    [ProducesResponseType<CsrfTokenResponse>(StatusCodes.Status200OK)]
    [AllowAnonymous]
    public ActionResult<CsrfTokenResponse> Csrf() => Ok(new CsrfTokenResponse(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!));

    [HttpPost("login", Name = "Login")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.UserName) || string.IsNullOrEmpty(command.Password)) return BadRequest();
        return await bus.InvokeAsync<bool>(command) ? NoContent() : Unauthorized();
    }

    [HttpGet("me", Name = "GetCurrentUser")]
    [ProducesResponseType<AuthenticatedUser>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthenticatedUser>> Me()
    {
        var user = await bus.InvokeAsync<AuthenticatedUser?>(new CurrentUserQuery());
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpPost("logout", Name = "Logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        await bus.InvokeAsync(new LogoutCommand());
        return NoContent();
    }

    [HttpPost("change-temporary-password", Name = "ChangeTemporaryPassword")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangeTemporaryPassword(ChangeTemporaryPasswordCommand command, CancellationToken token) =>
        await bus.InvokeAsync<bool>(command, token)
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status400BadRequest, title: "The password could not be changed.");
}
