using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Identity.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize(Roles = SystemRoles.Administrator), Route("api/settings/roles")]
public sealed class RolesController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetRoleSettings")]
    [ProducesResponseType<RoleSettingsCatalog>(200)]
    public async Task<ActionResult<RoleSettingsCatalog>> Get(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<RoleSettingsCatalog>(new GetRoleSettings(), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost(Name = "CreateRoleSettings")]
    [ProducesResponseType<RoleSettingsItem>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<RoleSettingsItem>> Create(RoleSettingsRequest request, CancellationToken token) => Save(null, request, token);

    [HttpPut("{id}", Name = "UpdateRoleSettings")]
    [ProducesResponseType<RoleSettingsItem>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<RoleSettingsItem>> Update(string id, RoleSettingsRequest request, CancellationToken token) => Save(id, request, token);

    [HttpDelete("{id}", Name = "DeleteRoleSettings")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Delete(string id, CancellationToken token)
    {
        try { await bus.InvokeAsync(new DeleteRoleSettings(id), token); return NoContent(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
    }

    private async Task<ActionResult<RoleSettingsItem>> Save(string? id, RoleSettingsRequest request, CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<RoleSettingsItem>(new SaveRoleSettings(id, request), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (DbUpdateException) { return Conflict(); }
    }
}
