using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Services;

public static class AgentWarmupFlow
{
    public const string ConfigurationError = "Warmup must be enabled for every map before starting this tournament.";

    public static bool IsConfigured(AgentTournamentDetail? detail) => detail is not null &&
        detail.Warmup.Enabled && detail.Maps.Count > 0 && detail.Maps.All(m => m.WarmupEnabled) &&
        (detail.Maps.Count == 1 || detail.Warmup.BeforeEveryMap);

    public static string? NextAction(string phase) => phase switch
    {
        "Upcoming" or "Prepared" => "warmup",
        "Warmup" => "start",
        _ => null
    };

    public static bool CanStartOfficial(string phase) => phase == "Warmup";
}
