namespace CorleonMatch.Application.Tournaments;
public sealed record GetPlayerCatalogQuery;
public sealed record PlayerCatalogItem(string Id, string DisplayName, bool IsBot, string? AvatarUrl = null,
    int? Matches = null, double? Kd = null, double? WinRate = null, decimal? Rating = null);
