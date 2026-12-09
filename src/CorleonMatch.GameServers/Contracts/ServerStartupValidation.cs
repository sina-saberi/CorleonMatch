namespace CorleonMatch.GameServers.Contracts;

public static class ServerStartupValidation
{
    public static void EnsureCanStart(bool isOwned, bool canManage)
    {
        if (isOwned) throw new InvalidOperationException("An owned server already exists.");
        if (!canManage) throw new UnauthorizedAccessException("Server management required.");
    }

    public static string ValidateInstallation(string? path, Func<string?, string?> normalize, Func<string?, bool> isValid)
    {
        var root = normalize(path);
        if (root is null || !isValid(root)) throw new InvalidOperationException("Invalid game installation.");
        return root;
    }
}