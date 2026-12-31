using CorleonMatch.Application.Pulse;
using CorleonMatch.Application.Pulse.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/pulse"), TypeFilter(typeof(PulseExceptionFilter))]
[ProducesResponseType<ProblemDetails>(400), ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(403), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ProblemDetails>(409)]
public sealed class PulseReadStateController(IMessageBus bus) : ControllerBase
{
    [HttpPost("{id:guid}/read", Name = "ObservePulse"), ProducesResponseType<PulseView>(200)]
    public async Task<PulseView> Observe(Guid id, PulseReadRequest request, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(new ObservePulse(id, request.Dismiss), token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(id), token);
    }

    [HttpPost("read-all", Name = "MarkAllPulsesRead"), ProducesResponseType<PulseInbox>(200)]
    public async Task<PulseInbox> ReadAll(CancellationToken token)
    {
        await bus.InvokeAsync<int>(new MarkAllPulsesRead(), token);
        return await bus.InvokeAsync<PulseInbox>(new GetPulseInbox(), token);
    }
}
