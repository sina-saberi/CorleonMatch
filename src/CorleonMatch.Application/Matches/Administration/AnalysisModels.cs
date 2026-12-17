namespace CorleonMatch.Application.Matches.Administration;

public sealed record AnalysisSummary(Guid Id, Guid MapMatchId, Guid Version, string Status, string Publication,
    string DiagnosticCode, string ExtractorVersion, string PolicyVersion, int AttemptCount, DateOnly CreatedDate, TimeOnly CreatedTime);
public sealed record AnalysisPlayer(Guid Id, string Name, bool IsBot, int? Rounds, int? Kills,
    int? Deaths, int? Assists, int? Headshots, int? EffectiveEnemyDamage, int? Shots, int? Hits, string CoverageJson);
public sealed record AnalysisRound(int Sequence, bool Eligible, string? Winner, string? CounterTerroristTeam);
public sealed record AnalysisDetails(AnalysisSummary Revision, int? AlphaScore, int? BravoScore, IReadOnlyList<AnalysisRound> Rounds,
    IReadOnlyList<AnalysisPlayer> Players);
public sealed record GetMatchAnalyses(Guid MapMatchId, int Skip = 0);
public sealed record GetMatchAnalysis(Guid MapMatchId, Guid RevisionId);
public sealed record RetryMatchAnalysis(Guid MapMatchId, Guid RevisionId, Guid RequestId, Guid ExpectedVersion);
