using System.Globalization;
using System.Net;
using System.Net.Sockets;
using CorleonMatch.Application.Agent.Commands;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Application.Agent.Models;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Agent.Handlers;

public static class RegisterAgentServerHandler
{
    public static async Task<string> Handle(RegisterAgentServerCommand command, IAuthenticationService authentication,
        IRepository<Tournament> tournaments, IAgentServerRegistry registry, CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync();
        if (user is null) return "Unauthorized";
        var t = await tournaments.FindAsync([command.TournamentId], token);
        if (t is null || t.IsArchived || t.Status is not (TournamentStatus.Upcoming or TournamentStatus.Ongoing)) return "NotFound";
        if (!AgentTournamentProjection.Summary(t, user).CanManage) return "Forbidden";
        if (t.Version != command.Version) return "Conflict";
        if (command.InstanceId == Guid.Empty || !IPAddress.TryParse(command.Address, out var ip) ||
            ip.AddressFamily != AddressFamily.InterNetwork || !IsLan(ip) ||
            command.Port is < 1 or > 65535 || command.Password is null || command.Password.Length is < 16 or > 128 ||
            !command.Password.All(char.IsAsciiLetterOrDigit)) return "Invalid";
        var observed = command.ObservedGameIds ?? [];
        if (observed.Length > 64 || observed.Any(id => !IsGameId(id)) ||
            observed.Distinct(StringComparer.Ordinal).Count() != observed.Length) return "Invalid";
        var sides = command.ObservedSides;
        if (sides is not null && (sides.Count != observed.Length ||
            sides.Any(p => !IsGameId(p.Key) || p.Value is < 0 or > 3 || !observed.Contains(p.Key, StringComparer.Ordinal))))
            return "Invalid";
        return registry.Renew(t.Id, t.Version, user.Id, command.InstanceId,
            new(ip.ToString(), command.Port, command.Password), observed, sides)
            ? "Registered" : "Conflict";
    }

    private static bool IsGameId(string? id) =>
        id is { Length: 17 } && ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value) &&
        value > 76561197960265728UL && value <= 76561197960265728UL + uint.MaxValue &&
        id == value.ToString(CultureInfo.InvariantCulture);

    private static bool IsLan(IPAddress ip)
    {
        var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168);
    }
}