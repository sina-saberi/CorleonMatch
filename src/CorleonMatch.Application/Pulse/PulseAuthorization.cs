using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Authentication.Models;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Pulse;

public static class PulseAuthorization
{
    public static async Task<AuthenticatedUser> RequireAsync(IAuthenticationService authentication, bool administrator = false)
    {
        var actor = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        if (actor.MustChangePassword || administrator && !actor.HasPermission(Permissions.Administration.ManagePulse)) throw new UnauthorizedAccessException();
        return actor;
    }
}
