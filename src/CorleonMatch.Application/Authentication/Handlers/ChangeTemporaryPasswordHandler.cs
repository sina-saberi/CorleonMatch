using CorleonMatch.Application.Authentication.Commands;
using CorleonMatch.Application.Authentication.Interfaces;

namespace CorleonMatch.Application.Authentication.Handlers;

public static class ChangeTemporaryPasswordHandler
{
    public static Task<bool> Handle(ChangeTemporaryPasswordCommand command, IAuthenticationService authentication) =>
        command.CurrentPassword == command.NewPassword
            ? Task.FromResult(false)
            : authentication.ChangeTemporaryPasswordAsync(command.CurrentPassword, command.NewPassword);
}
