namespace CorleonMatch.Application.Authentication;

public static class LogoutHandler
{
    public static Task Handle(LogoutCommand command, IAuthenticationService authentication) =>
        authentication.LogoutAsync();
}
