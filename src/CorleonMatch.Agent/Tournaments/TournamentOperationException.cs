namespace CorleonMatch.Agent.Tournaments;

/// <summary>Represents an operational tournament failure.</summary>
internal sealed class TournamentOperationException(string message, Exception? diagnostic = null) : InvalidOperationException(message, diagnostic)
{
    internal static InvalidOperationException FromServerReply(string reply, string fallback)
    {
        const string prefix = "CM_ERROR ";
        foreach (var line in reply.Split('\n', StringSplitOptions.TrimEntries))
        {
            if (!line.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var reason = line[prefix.Length..];
            if (reason is "already configured or missing config" or "config not found" or "invalid bot difficulty" or
                "Unsupported engine pause interface; update Corleon gamedata for this CS:S build" or
                "Attendance changes require warmup or an active map" or "Invalid attendance value" or
                "Each team must retain a playing member" or "Unknown roster player" or
                "Start warmup before starting the official match" or "SourceTV is not connected" or
                "Every roster player must be connected, on the assigned team and have spawned during this warmup" or
                "Both teams must have a playing roster member" or "Engine did not pause" or "Engine did not resume" or
                "SourceTV drain did not advance enough engine frames; recording retained for reconciliation")
                return new TournamentOperationException(reason);
        }
        return new TournamentOperationException(fallback, new InvalidOperationException(reply));
    }
}
