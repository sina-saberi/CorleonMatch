namespace CorleonMatch.Application.Settings.Monitoring;

public sealed record GetSystemMonitoring;
public sealed record GetStorageUsage;
public sealed record GetStorageFiles(string Category, string? After);
public sealed record RemoveStorageFile(string Category, string Key, string Version);
public sealed record GetBackups;
public sealed record RequestBackup;
public sealed record DownloadBackup(Guid Id);
public sealed record RemoveBackup(Guid Id);

public sealed record SystemMonitoring(long ProcessBytes, long? MemoryUsedBytes, long? MemoryTotalBytes, string MemoryScope,
    long UptimeSeconds, long? DiskAvailableBytes, long? DiskTotalBytes);
public sealed record StorageCategory(string Category, long Bytes, long Count);
public sealed record StorageUsage(IReadOnlyList<StorageCategory> Categories, bool ObjectsAvailable, long? DatabaseBytes);
public sealed record StorageFile(string Key, long Bytes, string Version);
public sealed record StorageFiles(IReadOnlyList<StorageFile> Files, string? Next);
public sealed record BackupEntry(Guid Id, long Bytes, DateOnly CreatedDate, TimeOnly CreatedTime);
public sealed record BackupCatalog(IReadOnlyList<BackupEntry> Files, bool Busy, bool Failed, bool Automatic,
    DateOnly? NextDate, TimeOnly? NextTime);
public sealed record BackupDownload(Stream Content, string Name);
public sealed record BackupDownloadResult(BackupDownload? Download);

public interface IMonitoringStorage
{
    Task<StorageUsage> GetUsageAsync(CancellationToken token);
    Task<StorageFiles> GetFilesAsync(GetStorageFiles query, CancellationToken token);
    Task RemoveAsync(RemoveStorageFile command, CancellationToken token);
}

public interface IBackupOperations
{
    SystemMonitoring GetSystem();
    BackupCatalog GetCatalog();
    bool Request();
    BackupDownload? Open(Guid id);
    void Remove(Guid id);
}
