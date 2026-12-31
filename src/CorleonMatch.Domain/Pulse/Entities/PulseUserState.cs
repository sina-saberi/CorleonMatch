namespace CorleonMatch.Domain.Pulse.Entities;

public sealed class PulseUserState
{
    private PulseUserState() { }
    public Guid PulseId { get; private set; }
    public string UserId { get; private set; } = "";
    public Guid Version { get; private set; }
    public DateOnly? SeenDate { get; private set; }
    public TimeOnly? SeenTime { get; private set; }
    public DateOnly? DismissedDate { get; private set; }
    public TimeOnly? DismissedTime { get; private set; }
    public static PulseUserState Create(Guid pulseId, string userId) => new() { PulseId = pulseId, UserId = userId, Version = Guid.NewGuid() };
    public void Observe(bool dismiss, DateTime now)
    {
        if (!SeenDate.HasValue) { SeenDate = DateOnly.FromDateTime(now); SeenTime = TimeOnly.FromDateTime(now); }
        if (dismiss && !DismissedDate.HasValue) { DismissedDate = DateOnly.FromDateTime(now); DismissedTime = TimeOnly.FromDateTime(now); }
        Version = Guid.NewGuid();
    }
}

public sealed class PulseVote
{
    private PulseVote() { }
    public Guid PulseId { get; private set; }
    public string UserId { get; private set; } = "";
    public Guid OptionId { get; private set; }
    public string Channel { get; private set; } = "website";
    public DateOnly CreatedDate { get; private set; }
    public TimeOnly CreatedTime { get; private set; }
    public static PulseVote Create(Guid pulseId, string userId, Guid optionId, string channel, DateTime now) => new()
    { PulseId = pulseId, UserId = userId, OptionId = optionId, Channel = channel, CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now) };
    public void Change(Guid optionId) => OptionId = optionId;
}
