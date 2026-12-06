namespace CorleonMatch.Application.Authentication;

public interface IAuthenticationService
{
    Task<bool> LoginAsync(string userName, string password);
    Task LogoutAsync();
    Task<AuthenticatedUser?> CurrentUserAsync();
}
