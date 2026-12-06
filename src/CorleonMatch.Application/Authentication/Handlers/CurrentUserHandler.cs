namespace CorleonMatch.Application.Authentication;

public static class CurrentUserHandler
{
    public static Task<AuthenticatedUser?> Handle(CurrentUserQuery query, IAuthenticationService authentication) =>
        authentication.CurrentUserAsync();
}
