using CorleonMatch.Application.Settings.Monitoring;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CorleonMatch.Infrastructure.Monitoring;

public sealed class BackupWorker(IConfiguration config, IHostEnvironment environment, MonitoringStorage storage,
    ILogger<BackupWorker> logger) : BackgroundService, IBackupOperations
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);
    private const int Retained = 2;
    private readonly object state = new();
    private readonly SemaphoreSlim wake = new(0, 1);
    private bool busy;
    private bool failed;
    private DateTime? nextAutomatic;

    private string Root => Path.GetFullPath(config["Monitoring:BackupDirectory"] ??
        (environment.IsDevelopment() ? "ClientApp/.local/backups" : "Backups"), environment.ContentRootPath);
    private string ScheduleFile => Path.Combine(Root, ".automatic");
    private bool Automatic => config.GetValue("Monitoring:AutomaticBackups", true);

    public SystemMonitoring GetSystem() => SystemMeasurements.Read(Root);

    public BackupCatalog GetCatalog()
    {
        lock (state)
        {
            var next = nextAutomatic;
            var files = Archives().Take(Retained).Select(file =>
            {
                var utc = file.LastWriteTimeUtc;
                return new BackupEntry(Guid.ParseExact(Path.GetFileNameWithoutExtension(file.Name), "N"),
                    file.Length, DateOnly.FromDateTime(utc), TimeOnly.FromDateTime(utc));
            }).ToArray();
            return new(files, busy, failed, Automatic, next is null ? null : DateOnly.FromDateTime(next.Value),
                next is null ? null : TimeOnly.FromDateTime(next.Value));
        }
    }

    public bool Request()
    {
        lock (state)
        {
            if (busy) return false;
            busy = true;
            failed = false;
            wake.Release();
            return true;
        }
    }

    public BackupDownload? Open(Guid id)
    {
        lock (state)
        {
            try
            {
                var stream = new FileStream(ArchivePath(id), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                    65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
                return new(stream, $"corleonmatch-{File.GetLastWriteTimeUtc(stream.SafeFileHandle):yyyyMMdd-HHmmss}Z.zip");
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
    }

    public void Remove(Guid id)
    {
        lock (state)
        {
            if (Directory.Exists(Root)) File.Delete(ArchivePath(id));
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                TimeSpan wait;
                lock (state)
                {
                    InitializeDirectory();
                    wait = nextAutomatic <= DateTime.UtcNow ? TimeSpan.Zero : TimeSpan.FromMinutes(1);
                }
                var manual = await wake.WaitAsync(wait, stoppingToken);
                lock (state)
                {
                    if (!manual && (busy || nextAutomatic is null || nextAutomatic > DateTime.UtcNow)) continue;
                    if (!manual)
                    {
                        nextAutomatic = DateTime.UtcNow + Interval;
                        File.SetLastWriteTimeUtc(ScheduleFile, nextAutomatic.Value - Interval);
                    }
                    busy = true;
                    failed = false;
                }
                await CreateAsync(stoppingToken);
                lock (state) busy = false;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                // Storage and process exceptions can contain connection details. Report only the error type.
                logger.LogError("Backup operation failed ({ErrorType}).", error.GetType().Name);
                lock (state)
                {
                    wake.Wait(0);
                    busy = false;
                    failed = true;
                }
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private void InitializeDirectory()
    {
        if (!Directory.Exists(Root))
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(Root);
            else Directory.CreateDirectory(Root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        foreach (var partial in Directory.EnumerateFiles(Root).Where(path =>
            path.EndsWith(".partial", StringComparison.Ordinal) || path.EndsWith(".partial.pgpass", StringComparison.Ordinal)))
            if (Guid.TryParseExact(Path.GetFileName(partial).Split('.')[0], "N", out _)) File.Delete(partial);
        foreach (var old in Archives().Skip(Retained)) old.Delete();
        if (!Automatic) { nextAutomatic = null; return; }
        if (!File.Exists(ScheduleFile)) File.WriteAllBytes(ScheduleFile, []);
        nextAutomatic = File.GetLastWriteTimeUtc(ScheduleFile) + Interval;
    }

    private async Task CreateAsync(CancellationToken token)
    {
        var id = Guid.NewGuid();
        var zip = Path.Combine(Root, $"{id:N}.zip.partial");
        var dump = Path.Combine(Root, $"{id:N}.dump.partial");
        try
        {
            await storage.WriteBackupAsync(zip, dump, token);
            lock (state)
            {
                File.SetLastWriteTimeUtc(zip, DateTime.UtcNow);
                var existing = Archives().Skip(Retained - 1).ToArray();
                var final = ArchivePath(id);
                File.Move(zip, final);
                try { foreach (var old in existing) old.Delete(); }
                catch { File.Delete(final); throw; }
            }
        }
        finally
        {
            File.Delete(zip);
            File.Delete(dump);
            File.Delete(dump + ".pgpass");
        }
    }

    private IEnumerable<FileInfo> Archives() => !Directory.Exists(Root) ? [] : new DirectoryInfo(Root).EnumerateFiles("*.zip")
        .Where(file => Guid.TryParseExact(Path.GetFileNameWithoutExtension(file.Name), "N", out _) &&
            !file.Attributes.HasFlag(FileAttributes.ReparsePoint))
        .OrderByDescending(file => file.LastWriteTimeUtc).ThenByDescending(file => file.Name);

    private string ArchivePath(Guid id) => Path.Combine(Root, $"{id:N}.zip");
}
