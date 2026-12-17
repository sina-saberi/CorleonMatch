using CorleonMatch.Application.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public sealed class DashboardController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetDashboard")]
    [ProducesResponseType<DashboardSummary>(200)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<DashboardSummary>> Get(CancellationToken token)
    {
        try { return Ok(await bus.InvokeAsync<DashboardSummary>(new GetDashboard(), token)); }
        catch (UnauthorizedAccessException) { return Unauthorized(); }
    }
}
