using CorleonMatch.Application.Players.Models;
using CorleonMatch.Application.Authentication.Models;

namespace CorleonMatch.Application.Players.Interfaces;

public interface IPlayerAccountService
{
    Task<PlayerAccountDetails?> GetAsync(string id, CancellationToken token);
    Task<PlayerPasswordReceipt> CreateAsync(string displayName, string userName, string? email, string role, AuthenticatedUser actor, CancellationToken token);
    Task UpdateAsync(string id, string displayName, string userName, string? email, string? role, bool? isDisabled, AuthenticatedUser actor, CancellationToken token, PlayerAvatarImage? avatar = null);
    Task<string?> GetAvatarUrlAsync(string id, CancellationToken token);
    Task<IReadOnlyDictionary<string, string>> GetAvatarUrlsAsync(IReadOnlyCollection<string> ids, CancellationToken token);
    Task<PlayerAvatarImage?> GetAvatarAsync(string id, string? version, CancellationToken token);
    Task<PlayerPasswordReceipt> ResetPasswordAsync(string id, AuthenticatedUser actor, CancellationToken token);
    Task DeleteAsync(string id, AuthenticatedUser actor, CancellationToken token);
}
