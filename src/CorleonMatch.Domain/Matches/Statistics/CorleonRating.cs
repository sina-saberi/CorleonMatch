namespace CorleonMatch.Domain.Matches.Statistics;

public static class CorleonRating
{
    public const string Version = "corleon-rating-v1";

    public static decimal? Calculate(int? kills, int? rounds, int? assists, int? damage, int? survived)
    {
        if (kills is null || rounds is null or <= 0 || assists is null || damage is null || survived is null ||
            kills < 0 || assists < 0 || damage < 0 || survived < 0 || survived > rounds) return null;
        var r = (decimal)rounds.Value;
        return .40m * (kills.Value / r / .70m) + .30m * (damage.Value / r / 75m) +
            .20m * (survived.Value / r / .35m) + .10m * (assists.Value / r / .15m);
    }
}
