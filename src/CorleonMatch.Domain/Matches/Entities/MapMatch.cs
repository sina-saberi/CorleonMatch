using CorleonMatch.Domain.Matches.Enums;

namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MapMatch
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid TournamentId { get; init; }
    public required Guid TournamentMapId { get; init; }
    public required string MapName { get; init; }
    public required string SettingsJson { get; init; }
    public string? MapSha256 { get; init; }
    public MapMatchStatus Status { get; private set; } = MapMatchStatus.Pending;
    public Guid Version { get; private set; } = Guid.NewGuid();
}
