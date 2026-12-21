using CorleonMatch.Application.Authentication.Models;

namespace CorleonMatch.Application.Authentication.Interfaces;

public interface IAuthenticationService
{
    Task<bool> LoginAsync(string userName, string password);
    Task LogoutAsync();
    Task<bool> ChangeTemporaryPasswordAsync(string currentPassword, string newPassword);
    Task<AuthenticatedUser?> CurrentUserAsync();
}
