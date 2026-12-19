namespace CorleonMatch.Domain.Players;

// Player identity is independent of authentication. Bots never have login accounts.
public sealed class Player
{
    private Player() { }
    public string Id { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public bool IsBot { get; private set; }
    public static Player Human(string id, string name) => new() { Id = id, DisplayName = name };

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > 256) throw new ArgumentException("Player name is too long.", nameof(name));
        DisplayName = name.Trim();
    }
}
