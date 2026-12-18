using CorleonMatch.Application.Matches.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController(IMessageBus bus) : ControllerBase
{
    [HttpGet("matches", Name = "GetHistoricalResults")]
    [ProducesResponseType<HistoricalResultPage>(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<HistoricalResultPage>> Get([FromQuery] int skip = 0, CancellationToken token = default)
    {
        if (skip < 0 || skip > int.MaxValue - 21) return BadRequest();
        try { return Ok(await bus.InvokeAsync<HistoricalResultPage>(new GetHistoricalResults(skip), token)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
