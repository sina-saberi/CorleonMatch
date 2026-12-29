namespace CorleonMatch.Application.Tournaments;
public sealed record GetTournamentCatalogQuery;
public sealed record TournamentCatalogItem(Guid Id, string Name, string Status, bool Archived,
    DateOnly ScheduledDate, TimeOnly ScheduledTime, int Capacity, int PlayerCount, string[] Maps,
    int CompletedMatches, bool MapProgressAvailable, string? Winner);
