using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Domain.Identity.Constants;

namespace CorleonMatch.Application.Settings.Monitoring;

public static class MonitoringHandler
{
    public static async Task<SystemMonitoring> Handle(GetSystemMonitoring query, IAuthenticationService auth, IBackupOperations backups)
    {
        await AuthorizeAsync(auth);
        return backups.GetSystem();
    }

    public static async Task<StorageUsage> Handle(GetStorageUsage query, IAuthenticationService auth, IMonitoringStorage storage, CancellationToken token)
    {
        await AuthorizeAsync(auth);
        return await storage.GetUsageAsync(token);
    }

    public static async Task<StorageFiles> Handle(GetStorageFiles query, IAuthenticationService auth, IMonitoringStorage storage, CancellationToken token)
    {
        await AuthorizeAsync(auth);
        return await storage.GetFilesAsync(query, token);
    }

    public static async Task Handle(RemoveStorageFile command, IAuthenticationService auth, IMonitoringStorage storage, CancellationToken token)
    {
        await AuthorizeAsync(auth);
        await storage.RemoveAsync(command, token);
    }

    public static async Task<BackupCatalog> Handle(GetBackups query, IAuthenticationService auth, IBackupOperations backups)
    {
        await AuthorizeAsync(auth);
        return backups.GetCatalog();
    }

    public static async Task<BackupCatalog> Handle(RequestBackup command, IAuthenticationService auth, IBackupOperations backups)
    {
        await AuthorizeAsync(auth);
        if (!backups.Request()) throw new InvalidOperationException("A backup is already queued or running.");
        return backups.GetCatalog();
    }

    public static async Task<BackupDownloadResult> Handle(DownloadBackup query, IAuthenticationService auth, IBackupOperations backups)
    {
        await AuthorizeAsync(auth);
        return new(backups.Open(query.Id));
    }

    public static async Task Handle(RemoveBackup command, IAuthenticationService auth, IBackupOperations backups)
    {
        await AuthorizeAsync(auth);
        backups.Remove(command.Id);
    }

    private static async Task AuthorizeAsync(IAuthenticationService auth)
    {
        var user = await auth.CurrentUserAsync();
        if (user is null || !user.Roles.Contains(SystemRoles.Administrator)) throw new UnauthorizedAccessException();
    }
}
