namespace CorleonMatch.Application.Players.Models;

public sealed record PlayerCareerSummary(int Matches, double? Kd, double? WinRate, decimal? Rating);
