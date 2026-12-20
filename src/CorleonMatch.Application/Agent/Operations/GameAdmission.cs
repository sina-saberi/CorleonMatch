using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Agent.Operations;

public sealed record CreateGameAdmissionTicket(Guid RunId, int MapIndex, string GameId);
public sealed record GameAdmissionReceipt(string Ticket)
{
    public override string ToString() => "Game admission receipt";
}
public sealed record CompleteGameAdmission(string Ticket, string UserName, string Password)
{
    public override string ToString() => "Complete game admission";
}
public sealed record GameAdmissionResult(bool Linked, string? UserId = null, Guid? TournamentId = null);

public interface IGameAdmissionService
{
    Task<GameAdmissionReceipt> CreateAsync(CreateGameAdmissionTicket command, AuthenticatedUser host, CancellationToken token);
    Task<GameAdmissionResult> CompleteAsync(CompleteGameAdmission command, CancellationToken token);
}

public static class GameAdmissionHandler
{
    public static async Task<GameAdmissionReceipt> Handle(CreateGameAdmissionTicket command, IAuthenticationService authentication,
        IGameAdmissionService admissions, CancellationToken token)
    {
        var host = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (!(host.HasPermission(Permissions.Tournaments.ManageOwn) || host.CanManageAllAgentTournaments())) throw new UnauthorizedAccessException();
        return await admissions.CreateAsync(command, host, token);
    }

    public static Task<GameAdmissionResult> Handle(CompleteGameAdmission command, IGameAdmissionService admissions, CancellationToken token) =>
        admissions.CompleteAsync(command, token);
}
