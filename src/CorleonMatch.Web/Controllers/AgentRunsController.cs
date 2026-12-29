using CorleonMatch.Web.Realtime.Services;
using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;
using CorleonMatch.Application.Agent.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wolverine;
namespace CorleonMatch.Web.Controllers;
[ApiController, Authorize, Route("api/agent/runs")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[ProducesResponseType(401),ProducesResponseType(403),ProducesResponseType(404)]
[ProducesResponseType<ProblemDetails>(400)]
public sealed class AgentRunsController(IMessageBus bus, TournamentNotifications notifications):ControllerBase
{
    [HttpPost(Name="ClaimTournamentRun"), ProducesResponseType<TournamentRunState>(200), ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<TournamentRunState>> Claim(ClaimTournamentRunCommand c,CancellationToken token)=>Invoke(c,token);
    [HttpPut(Name="ObserveTournamentRun"), ProducesResponseType<TournamentRunState>(200), ProducesResponseType<ProblemDetails>(409)]
    public Task<ActionResult<TournamentRunState>> Observe(ObserveTournamentRunCommand c,CancellationToken token)=>Invoke(c,token);
    [HttpGet("{tournamentId:guid}",Name="GetTournamentRun"), ProducesResponseType<TournamentRunState>(200), ProducesResponseType(204)]
    public Task<ActionResult<TournamentRunState>> Get(Guid tournamentId,CancellationToken token)=>Invoke(new GetTournamentRunQuery(tournamentId),token);
    private async Task<ActionResult<TournamentRunState>> Invoke(object command,CancellationToken token)
    {
        try
        {
            var result = await bus.InvokeAsync<TournamentRunState?>(command, token);
            if (result is null) return command is GetTournamentRunQuery ? NoContent() : NotFound();
            if (command is not GetTournamentRunQuery)
                await notifications.ChangedAsync(result.TournamentId, operational: true,
                    catalog: command is ClaimTournamentRunCommand || result.Phase is "MapComplete" or "Stopped" or "Completed");
            return Ok(result);
        }
        catch(UnauthorizedAccessException) { return Forbid(); }
        catch(KeyNotFoundException) { return NotFound(); }
        catch(ArgumentException e) { return Problem(statusCode:400,title:e.Message); }
        catch(TournamentOperationRejectedException e)
        { return Problem(statusCode:409,title:e.Message,extensions:new Dictionary<string, object?> { ["code"] = e.Code }); }
        catch(InvalidOperationException e) { return Problem(statusCode:409,title:e.Message); }
        catch(DbUpdateConcurrencyException) { return Problem(statusCode:409,title:"Tournament changed. Refresh and retry."); }
        catch(DbUpdateException e) when(e.InnerException is Npgsql.PostgresException {SqlState:"23505"}) { return Problem(statusCode:409,title:"Another tournament is active; its server must be stopped before starting another."); }
    }
}
