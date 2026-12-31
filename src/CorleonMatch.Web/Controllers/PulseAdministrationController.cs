using CorleonMatch.Application.Pulse;
using CorleonMatch.Application.Pulse.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CorleonMatch.Web.Controllers;

[ApiController, Authorize, Route("api/pulse/admin"), TypeFilter(typeof(PulseExceptionFilter))]
[ProducesResponseType<ProblemDetails>(400), ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(403), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ProblemDetails>(409)]
public sealed class PulseAdministrationController(IMessageBus bus) : ControllerBase
{
    [HttpGet(Name = "GetPulseAdminCatalog"), ProducesResponseType<PulseCatalog>(200)]
    public Task<PulseCatalog> Catalog(CancellationToken token, string? search = null, string? type = null, string? status = null, bool oldest = false, int page = 0, int pageSize = 8) =>
        bus.InvokeAsync<PulseCatalog>(new GetPulseCatalog(true, search, type, status, oldest, page, pageSize), token);

    [HttpGet("{id:guid}", Name = "GetPulseAdmin"), ProducesResponseType<PulseView>(200)]
    public Task<PulseView> Detail(Guid id, CancellationToken token) => bus.InvokeAsync<PulseView>(new GetPulse(id, true), token);

    [HttpPost(Name = "CreatePulse"), ProducesResponseType<PulseView>(200)]
    public async Task<PulseView> Create(PulseEditor request, CancellationToken token)
    {
        var id = await bus.InvokeAsync<Guid>(new SavePulse(null, request), token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(id, true), token);
    }

    [HttpPut("{id:guid}", Name = "UpdatePulse"), ProducesResponseType<PulseView>(200)]
    public async Task<PulseView> Update(Guid id, PulseEditor request, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(new SavePulse(id, request), token);
        return await bus.InvokeAsync<PulseView>(new GetPulse(id, true), token);
    }

    [HttpDelete("{id:guid}", Name = "DeletePulse"), ProducesResponseType(204)]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] Guid version, CancellationToken token)
    {
        await bus.InvokeAsync<Guid>(new ManagePulse(id, version, "delete"), token);
        return NoContent();
    }
}
