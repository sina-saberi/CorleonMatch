namespace CorleonMatch.Application.Authentication;

public static class LoginHandler
{
    public static Task<bool> Handle(LoginCommand command, IAuthenticationService authentication) =>
        authentication.LoginAsync(command.UserName, command.Password);
}
