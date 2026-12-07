namespace CorleonMatch.Domain.Tournaments.Policies;

public static class TournamentAccess
{
    public static bool CanManage(string userId, string hostUserId, bool isAdministrator)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(hostUserId);
        return isAdministrator || string.Equals(userId, hostUserId, StringComparison.Ordinal);
    }
}
