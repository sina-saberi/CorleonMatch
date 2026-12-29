namespace CorleonMatch.Application.Matches.Replays;

public sealed record GetTournamentReplayAssetQuery(Guid TournamentId, string Name);
public sealed record TournamentReplayAssetResult(ReplayAsset? Asset);
public sealed record ReplayAsset(Stream Content, string Version);

public interface IReplayAssetStorage
{
    ReplayAsset? Open(string name);
}
