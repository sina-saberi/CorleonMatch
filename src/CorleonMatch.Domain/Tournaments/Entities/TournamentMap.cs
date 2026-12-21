namespace CorleonMatch.Domain.Tournaments.Entities;

public sealed class TournamentMap
{
    private TournamentMap() { }
    internal TournamentMap(Guid tournamentId, string mapName, int order, bool warmupEnabled, string? warmupMapName = null)
    {
        Id = Guid.NewGuid(); TournamentId = tournamentId; MapName = mapName;
        Order = order; WarmupEnabled = warmupEnabled; WarmupMapName = warmupMapName;
    }
    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public string MapName { get; private set; } = null!;
    public int Order { get; private set; }
    public bool WarmupEnabled { get; private set; }
    public string? WarmupMapName { get; private set; }
    internal void Configure(string mapName, bool warmupEnabled, string? warmupMapName = null)
    {
        MapName = mapName;
        WarmupEnabled = warmupEnabled;
        WarmupMapName = warmupMapName;
    }
}
