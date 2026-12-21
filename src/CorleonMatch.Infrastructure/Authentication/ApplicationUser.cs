using Microsoft.AspNetCore.Identity;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public string? AvatarObjectKey { get; set; }
    public bool IsDisabled { get; set; }
    public bool MustChangePassword { get; set; }
    // Legacy accounts have no known creation timestamp.
    public ApplicationUser()
    {
        var now = DateTime.UtcNow;
        CreatedDate = DateOnly.FromDateTime(now);
        CreatedTime = TimeOnly.FromDateTime(now);
    }

    public DateOnly? CreatedDate { get; set; }
    public TimeOnly? CreatedTime { get; set; }
    public DateOnly? UpdatedDate { get; set; }
    public TimeOnly? UpdatedTime { get; set; }
}
