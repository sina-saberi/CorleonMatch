using CorleonMatch.Application.Authentication.Commands;
using CorleonMatch.Application.Authentication.Interfaces;

namespace CorleonMatch.Application.Authentication.Handlers;

public static class LoginHandler
{
    public static Task<bool> Handle(LoginCommand command, IAuthenticationService authentication) =>
        authentication.LoginAsync(command.UserName, command.Password);
}
