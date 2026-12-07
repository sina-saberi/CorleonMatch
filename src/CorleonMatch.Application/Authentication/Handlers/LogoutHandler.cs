using CorleonMatch.Application.Authentication.Commands;
using CorleonMatch.Application.Authentication.Interfaces;

namespace CorleonMatch.Application.Authentication.Handlers;

public static class LogoutHandler
{
    public static Task Handle(LogoutCommand command, IAuthenticationService authentication) =>
        authentication.LogoutAsync();
}
