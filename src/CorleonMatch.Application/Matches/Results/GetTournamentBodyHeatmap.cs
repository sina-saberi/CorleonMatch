using Wolverine;

namespace CorleonMatch.Application.Matches.Results;

/// <summary>Filters the tournament's existing authorized revision scope by attacking player and weapon.</summary>
public sealed record GetTournamentBodyHeatmap(Guid TournamentId, Guid? MapId = null,
    string? Team = null, string? Player = null, string? Weapon = null);

/// <summary>Reuses result authorization and revision selection without opening a second persistence path.</summary>
public static class GetTournamentBodyHeatmapHandler
{
    /// <summary>Calculates filtered counts and percentages after loading the established tournament results.</summary>
    public static async Task<BodyHeatmapReport> Handle(GetTournamentBodyHeatmap query, IMessageBus bus, CancellationToken token)
    {
        if (query.Team is not (null or "Alpha" or "Bravo") || query.Player?.Length > 450 ||
            query.Weapon is { Length: > 128 } || query.Weapon is not null &&
            (query.Weapon.Length == 0 || query.Weapon.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')))
            throw new ArgumentException("Invalid body heatmap filter.");
        var result = await bus.InvokeAsync<TournamentResults>(new GetTournamentResults(query.TournamentId), token);
        if (query.MapId is not null && !result.Maps.Any(m => m.TournamentMapId == query.MapId) ||
            query.Player is not null && !result.Maps.SelectMany(m => m.Players).Any(p => p.UserId == query.Player))
            throw new ArgumentException("Unknown tournament body heatmap filter.");
        return BodyHeatmapCalculator.Build(result.Maps, query.MapId, query.Team, query.Player, query.Weapon);
    }
}
