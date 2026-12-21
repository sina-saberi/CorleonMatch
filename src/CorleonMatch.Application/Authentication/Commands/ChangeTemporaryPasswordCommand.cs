using System.ComponentModel.DataAnnotations;

namespace CorleonMatch.Application.Authentication.Commands;

public sealed record ChangeTemporaryPasswordCommand(
    [Required, StringLength(256)] string CurrentPassword,
    [Required, StringLength(256)] string NewPassword)
{
    public override string ToString() => "Change temporary password";
}
