using CorleonMatch.Application.Pulse;
using CorleonMatch.Application.Pulse.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/pulse/admin/{id:guid}"), TypeFilter(typeof(PulseExceptionFilter))]
[ProducesResponseType<ProblemDetails>(400), ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(403), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ProblemDetails>(409)]
public sealed class PulseOperationsController(IMessageBus bus) : ControllerBase
{
    [HttpPost("publish", Name = "PublishPulse"), ProducesResponseType<PulseView>(200)]
    public Task<PulseView> Publish(Guid id, PulsePublication request, CancellationToken token) => Change(new(id, request.Version, "publish", request.Date, request.Time), token);
    [HttpPost("archive", Name = "ArchivePulse"), ProducesResponseType<PulseView>(200)]
    public Task<PulseView> Archive(Guid id, PulseVersion request, CancellationToken token) => Change(new(id, request.Version, "archive"), token);
    [HttpPost("restore", Name = "RestorePulse"), ProducesResponseType<PulseView>(200)]
    public Task<PulseView> Restore(Guid id, PulseVersion request, CancellationToken token) => Change(new(id, request.Version, "restore"), token);
    [HttpPost("close", Name = "ClosePulse"), ProducesResponseType<PulseView>(200)]
    public Task<PulseView> Close(Guid id, PulseVersion request, CancellationToken token) => Change(new(id, request.Version, "close"), token);
    [HttpPost("telegram/retry", Name = "RetryPulseTelegram"), ProducesResponseType<PulseView>(200)]
    public async Task<PulseView> Retry(Guid id, PulseRetryRequest request, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(new RetryPulseDelivery(id, request.ConfirmUncertain), token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(id, true), token);
    }
    private async Task<PulseView> Change(ManagePulse command, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(command, token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(command.Id, true), token);
    }
}
