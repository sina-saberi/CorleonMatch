using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Application.Authentication.Queries;

namespace CorleonMatch.Application.Authentication.Handlers;

public static class CurrentUserHandler
{
    public static Task<AuthenticatedUser?> Handle(CurrentUserQuery query, IAuthenticationService authentication) =>
        authentication.CurrentUserAsync();
}
