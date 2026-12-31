using CorleonMatch.Application.Pulse;
using CorleonMatch.Application.Pulse.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/pulse/admin/{id:guid}/viewers"), TypeFilter(typeof(PulseExceptionFilter))]
[ProducesResponseType<ProblemDetails>(400), ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(403), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ProblemDetails>(409)]
public sealed class PulseEngagementController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetPulseViewers"), ProducesResponseType<PulseViewerPage>(200)]
    public Task<PulseViewerPage> Viewers(Guid id, CancellationToken token, int page = 0, int pageSize = 10) =>
        bus.InvokeAsync<PulseViewerPage>(new GetPulseViewers(id, page, pageSize), token);
}
