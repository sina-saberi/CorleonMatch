namespace CorleonMatch.Application.Players.Models;

public sealed record PlayerProfile(string Id, string DisplayName, bool IsBot, PlayerAccountDetails? Account, string? AvatarUrl = null);
public sealed record PlayerAccountDetails(string UserName, string? Email, IReadOnlyList<string> Roles, bool IsDisabled,
    string? GameIdentity, string? Telegram);
public sealed record PlayerPasswordReceipt(string Id, string Password);
