namespace CorleonMatch.Realtime.Contracts.Protocol;

public static class RealtimeProtocol
{
    public const string AgentHubPath = "/hubs/agent";
    public const string TournamentsHubPath = "/hubs/tournaments";
    public const string Subscribe = "Subscribe";
    public const string CatalogChanged = "CatalogChanged";
    public const string SessionVisibilityChanged = "SessionVisibilityChanged";
    public const string TournamentChanged = "TournamentChanged";
    public const string IdentityChanged = "IdentityChanged";
    public const string Heartbeat = "Heartbeat";
    public const string GetTournaments = "GetTournaments";
    public const string GetTournament = "GetTournament";
    public const string GetIdentity = "GetIdentity";
    public const string LinkIdentity = "LinkIdentity";
    public const string ClaimRun = "ClaimRun";
    public const string ObserveRun = "ObserveRun";
    public const string PublishLivePlayers = "PublishLivePlayers";
    public const string LivePlayersChanged = "LivePlayersChanged";
}

public sealed record TournamentChange(Guid TournamentId, bool Operational);
public sealed record RealtimeResult<T>(int Status, T? Value = default, string? Error = null, string? ErrorCode = null);

public interface ITournamentEvents
{
    Task CatalogChanged();
    Task SessionVisibilityChanged();
    Task TournamentChanged(TournamentChange change);
    Task IdentityChanged();
    Task LivePlayersChanged(Models.TournamentLivePlayerSnapshot snapshot);
}
