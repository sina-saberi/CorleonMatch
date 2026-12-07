using Microsoft.AspNetCore.Identity;

namespace CorleonMatch.Infrastructure.Authentication;

public sealed class ApplicationRole : IdentityRole
{
    public ApplicationRole() { }
    public ApplicationRole(string name) : base(name) { }
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
}
