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
    private string? _steamId64;
    public string? SteamId64 { get => _steamId64; init => _steamId64 = value; }
    public bool IsBot { get; init; }

    public void SetGameIdentity(string gameId)
    {
        if (IsBot || gameId.Length != 17 || !gameId.All(char.IsAsciiDigit))
            throw new InvalidOperationException("Invalid match player game identity.");
        _steamId64 = gameId;
    }
}
