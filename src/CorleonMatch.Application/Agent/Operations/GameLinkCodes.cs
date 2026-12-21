using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;

namespace CorleonMatch.Application.Agent.Operations;

public sealed record CreateGameLinkCode;
public sealed record GameLinkCodeReceipt(string Code, string ExpiresDate, string ExpiresTime)
{
    public override string ToString() => "Game linking code receipt";
}
public sealed record RedeemGameLinkCode(Guid RunId, int MapIndex, string GameId, string Proof)
{
    public override string ToString() => "Redeem game linking code";
}
public interface IGameLinkCodeService
{
    Task<GameLinkCodeReceipt> CreateAsync(AuthenticatedUser actor, CancellationToken token);
    Task<GameAdmissionResult> RedeemAsync(RedeemGameLinkCode command, AuthenticatedUser host, CancellationToken token);
}
public static class GameLinkCodeHandler
{
    public static async Task<GameLinkCodeReceipt> Handle(CreateGameLinkCode command, IAuthenticationService authentication,
        IGameLinkCodeService codes, CancellationToken token) =>
        await codes.CreateAsync(await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException(), token);

    public static async Task<GameAdmissionResult> Handle(RedeemGameLinkCode command, IAuthenticationService authentication,
        IGameLinkCodeService codes, CancellationToken token) =>
        await codes.RedeemAsync(command, await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException(), token);
}
