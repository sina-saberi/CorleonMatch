using CorleonMatch.Domain.Matches.Enums;

namespace CorleonMatch.Domain.Matches.Entities;

public sealed class MatchAttempt
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MapMatchId { get; init; }
    public required Guid TournamentId { get; init; }
    public required Guid TournamentRunId { get; init; }
    public required int AttemptNumber { get; init; }
    public MatchAttemptStatus Status { get; private set; } = MatchAttemptStatus.Prepared;
    public DateOnly? StartedDate { get; private set; }
    public TimeOnly? StartedTime { get; private set; }
    public DateOnly? EndedDate { get; private set; }
    public TimeOnly? EndedTime { get; private set; }
    public string? TerminationReason { get; private set; }

    public void ConfirmCompleted()
    {
        if (Status is MatchAttemptStatus.Aborted or MatchAttemptStatus.Interrupted)
            throw new InvalidOperationException("An interrupted attempt cannot be confirmed complete.");
        Status = MatchAttemptStatus.Finished;
    }
}
