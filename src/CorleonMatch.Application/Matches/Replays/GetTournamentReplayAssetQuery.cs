namespace CorleonMatch.Application.Matches.Replays;

public sealed record GetTournamentReplayAssetQuery(Guid TournamentId, string Name);
public sealed record TournamentReplayAssetResult(Stream? Content);

public interface IReplayAssetStorage
{
    Stream? Open(string name);
}
