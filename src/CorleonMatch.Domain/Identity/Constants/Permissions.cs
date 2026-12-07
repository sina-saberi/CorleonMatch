namespace CorleonMatch.Domain.Identity.Constants;

public static class Permissions
{
    public static class Tournaments
    {
        public const string View = "tournaments.view";
        public const string Create = "tournaments.create";
        public const string Participate = "tournaments.participate";
        public const string ManageOwn = "tournaments.manage.own";
        public const string ManageAll = "tournaments.manage.all";
    }

    public static class Players
    {
        public const string View = "players.view";
    }

    public static class Reports
    {
        public const string View = "reports.view";
    }

    public static class Administration
    {
        public const string ManageUsers = "users.manage";
        public const string ManageRoles = "roles.manage";
        public const string ManageTelegram = "telegram.manage";
        public const string ViewAuditLogs = "audit.view";
        public const string ManageAgents = "agents.manage";
    }

    public static IReadOnlyList<string> PlayerDefaults { get; } = Array.AsReadOnly(new[]
    {
        Tournaments.View, Tournaments.Create, Tournaments.Participate,
        Tournaments.ManageOwn, Players.View, Reports.View
    });

    public static IReadOnlyList<string> AdministratorOnly { get; } = Array.AsReadOnly(new[]
    {
        Tournaments.ManageAll, Administration.ManageUsers, Administration.ManageRoles,
        Administration.ManageTelegram, Administration.ViewAuditLogs, Administration.ManageAgents
    });

    public static IReadOnlyList<string> All { get; } =
        Array.AsReadOnly(PlayerDefaults.Concat(AdministratorOnly).ToArray());

    public static bool IsDefined(string permission) => All.Contains(permission, StringComparer.Ordinal);
    public static bool IsAdministratorOnly(string permission) =>
        AdministratorOnly.Contains(permission, StringComparer.Ordinal);
}
