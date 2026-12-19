using CorleonMatch.Application.Players.Models;

namespace CorleonMatch.Application.Players.Interfaces;

public interface IPlayerAccountService
{
    Task<PlayerAccountDetails?> GetAsync(string id, CancellationToken token);
    Task<PlayerPasswordReceipt> CreateAsync(string displayName, string userName, string? email, string role, CancellationToken token);
    Task UpdateAsync(string id, string displayName, string userName, string? email, string? role, bool? isDisabled, CancellationToken token);
    Task<PlayerPasswordReceipt> ResetPasswordAsync(string id, CancellationToken token);
    Task DeleteAsync(string id, CancellationToken token);
}
