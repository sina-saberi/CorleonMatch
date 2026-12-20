using CorleonMatch.Application.Players.Models;
using CorleonMatch.Application.Players.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/players/{id}/avatar")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlayerAvatarsController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetPlayerAvatar")]
    [Produces("image/png", "image/jpeg", "image/webp")]
    [ProducesResponseType<byte[]>(200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Get(string id, [FromQuery] string? version, CancellationToken token)
    {
        try
        {
            var image = await bus.InvokeAsync<PlayerAvatarImage>(new GetPlayerAvatarQuery(id, version), token);
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(image.Content, image.ContentType);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
