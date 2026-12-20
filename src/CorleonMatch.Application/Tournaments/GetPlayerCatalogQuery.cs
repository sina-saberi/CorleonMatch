namespace CorleonMatch.Application.Tournaments;
public sealed record GetPlayerCatalogQuery;
public sealed record PlayerCatalogItem(string Id, string DisplayName, bool IsBot, string? AvatarUrl = null);
