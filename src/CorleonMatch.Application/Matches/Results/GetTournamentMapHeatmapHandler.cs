using Wolverine;

namespace CorleonMatch.Application.Matches.Results;

public static class GetTournamentMapHeatmapHandler
{
    public static async Task<MapHeatmapReport> Handle(GetTournamentMapHeatmap query, IMessageBus bus, CancellationToken token)
    {
        if (query.Team is not (null or "Alpha" or "Bravo") || query.Side is not (null or "CT" or "T") ||
            query.Mode is not ("Kills" or "Deaths") || query.Player is { Length: 0 or > 450 })
            throw new ArgumentException("Invalid map heatmap filter.");
        // Reuse the established permission, tournament access and revision selection boundary.
        var result = await bus.InvokeAsync<TournamentResults>(new GetTournamentResults(query.TournamentId), token);
        if (query.MapId is not null && !result.Maps.Any(m => m.TournamentMapId == query.MapId) ||
            query.Player is not null && !result.Maps.SelectMany(m => m.Players).Any(p => p.UserId == query.Player))
            throw new ArgumentException("Unknown map heatmap filter.");
        return MapHeatmapCalculator.Build(result.Maps, query);
    }
}
