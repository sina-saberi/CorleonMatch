namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchPlayer
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MapMatchId { get; init; }
    public required Guid TournamentId { get; init; }
    public required Guid TournamentParticipantId { get; init; }
    public required Guid TournamentTeamId { get; init; }
    public required string UserId { get; init; }
    public required string DisplayName { get; init; }
    public string? SteamId64 { get; init; }
    public bool IsBot { get; init; }
}
