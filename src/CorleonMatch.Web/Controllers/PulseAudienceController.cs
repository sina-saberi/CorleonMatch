using CorleonMatch.Application.Pulse;
using CorleonMatch.Application.Pulse.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/pulse"), TypeFilter(typeof(PulseExceptionFilter))]
[ProducesResponseType<ProblemDetails>(400), ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(403), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ProblemDetails>(409)]
public sealed class PulseAudienceController(IMessageBus bus) : ControllerBase
{
    [HttpGet("inbox", Name = "GetPulseInbox"), ProducesResponseType<PulseInbox>(200)]
    public Task<PulseInbox> Inbox(CancellationToken token) => bus.InvokeAsync<PulseInbox>(new GetPulseInbox(), token);
    [HttpGet(Name = "GetPulseHistory"), ProducesResponseType<PulseCatalog>(200)]
    public Task<PulseCatalog> History(CancellationToken token, int page = 0) => bus.InvokeAsync<PulseCatalog>(new GetPulseCatalog(false, Page: page), token);
    [HttpGet("{id:guid}", Name = "GetPulse"), ProducesResponseType<PulseView>(200)]
    public Task<PulseView> Detail(Guid id, CancellationToken token) => bus.InvokeAsync<PulseView>(new GetPulse(id), token);
    [HttpPost("{id:guid}/read", Name = "ObservePulse"), ProducesResponseType<PulseView>(200)]
    public async Task<PulseView> Observe(Guid id, PulseReadRequest request, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(new ObservePulse(id, request.Dismiss), token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(id), token);
    }
    [HttpPost("{id:guid}/vote", Name = "VotePulse"), ProducesResponseType<PulseView>(200)]
    public async Task<PulseView> Vote(Guid id, PulseVoteRequest request, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(new VotePulse(id, request.OptionId), token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(id), token);
    }
}
