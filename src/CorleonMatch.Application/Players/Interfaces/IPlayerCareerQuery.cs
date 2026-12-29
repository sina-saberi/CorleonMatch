using CorleonMatch.Application.Players.Models;

namespace CorleonMatch.Application.Players.Interfaces;

public interface IPlayerCareerQuery
{
    Task<IReadOnlyDictionary<string, PlayerCareerSummary>> ReadAsync(string[] playerIds, string? hostUserId, CancellationToken token);
}
