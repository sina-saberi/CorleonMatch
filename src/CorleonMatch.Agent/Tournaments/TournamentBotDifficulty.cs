namespace CorleonMatch.Agent.Tournaments;

// Stable presets for the seeded player identities, independent of names and teams.
// Values match CS:S difficulty levels: easy=0, normal=1, hard=2, expert=3.
/// <summary>Represents tournament bot difficulty settings.</summary>
public static class TournamentBotDifficulty
{
    public static int ForPlayer(string playerId) => playerId switch
    {
        "corleon-bot-01" => 3, // Vito
        "corleon-bot-02" => 3, // Michael
        "corleon-bot-03" => 2, // Sonny
        "corleon-bot-04" => 0, // Fredo
        "corleon-bot-05" => 1, // Tom
        "corleon-bot-06" => 2, // Barzini
        "corleon-bot-07" => 1, // Tattaglia
        "corleon-bot-08" => 2, // Sollozzo
        "corleon-bot-09" => 3, // Clemenza
        "corleon-bot-10" => 0, // Tessio
        _ => 1,
    };
}
