namespace CorleonMatch.Domain.Tournaments.Policies;

public static class TournamentParticipationPolicy
{
    public static void DemandCapacity(int participants, int capacity)
    {
        if (participants >= capacity) throw new InvalidOperationException("Tournament is full.");
    }
}
