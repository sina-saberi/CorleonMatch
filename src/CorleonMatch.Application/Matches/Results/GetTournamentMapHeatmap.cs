namespace CorleonMatch.Application.Matches.Results;

public sealed record GetTournamentMapHeatmap(Guid TournamentId, Guid? MapId = null,
    string? Team = null, string? Player = null, string? Side = null, string Mode = "Kills");

/// <summary>XY cell indices in the captured 128-unit world grid. Elevations are combined.</summary>
public sealed record MapHeatmapCell(int X, int Y, int Count);
public sealed record MapHeatmapReport(string Status, int CellSize, int CoveredPlayers, int TotalPlayers,
    int? MatchingEvents, IReadOnlyList<MapHeatmapCell> Cells);
