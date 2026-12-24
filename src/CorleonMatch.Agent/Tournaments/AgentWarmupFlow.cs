using CorleonMatch.Realtime.Contracts.Models;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Defines warmup phase selection and progression rules.</summary>
public static class AgentWarmupFlow
{
    public const string ConfigurationError = "Select at least one warmup map before starting this tournament.";

    public static bool IsConfigured(AgentTournamentDetail? detail) => detail is not null &&
        detail.Warmup.Enabled && detail.Maps.Count > 0 && detail.Maps.OrderBy(m => m.Order).First().WarmupEnabled &&
        (!detail.Warmup.BeforeEveryMap || detail.Maps.All(m => m.WarmupEnabled));

    public static string PracticeMap(AgentMap map) => map.WarmupEnabled ? map.WarmupMapName ?? map.Name : map.Name;

    public static bool NeedsOfficialMap(AgentMap map, string currentMap) =>
        !string.Equals(map.Name, currentMap, StringComparison.OrdinalIgnoreCase);

    public static string? NextAction(string phase) => phase switch
    {
        "Upcoming" or "Prepared" => "warmup",
        "Warmup" => "start",
        _ => null
    };

    public static bool CanStartOfficial(string phase) => phase == "Warmup";
}
