using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace CorleonMatch.Infrastructure.Monitoring;

public sealed class MonitoringDatabase(IConfiguration config, ILogger<MonitoringDatabase> logger)
{
    private bool IsSqlite => string.Equals(config["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
    private string ConnectionString => config.GetConnectionString("Default") ?? throw new InvalidOperationException("Database is not configured.");

    internal async Task<long?> GetSizeAsync(CancellationToken token)
    {
        try
        {
            if (IsSqlite)
            {
                await using var sqlite = new SqliteConnection(ConnectionString);
                await sqlite.OpenAsync(token);
                await using var query = sqlite.CreateCommand();
                query.CommandText = "SELECT page_count * page_size FROM pragma_page_count(), pragma_page_size()";
                return (long?)await query.ExecuteScalarAsync(token);
            }
            await using var postgres = new NpgsqlConnection(ConnectionString);
            await postgres.OpenAsync(token);
            await using var command = new NpgsqlCommand("SELECT pg_database_size(current_database())", postgres);
            return (long?)await command.ExecuteScalarAsync(token);
        }
        catch (System.Data.Common.DbException)
        {
            logger.LogWarning("Monitoring could not read the database size.");
            return null;
        }
    }

    internal async Task<string> DumpAsync(string path, CancellationToken token)
    {
        if (IsSqlite)
        {
            await using var source = new SqliteConnection(ConnectionString);
            await using var target = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
            await source.OpenAsync(token);
            await target.OpenAsync(token);
            source.BackupDatabase(target);
            return "corleonmatch.sqlite";
        }

        var connection = new NpgsqlConnectionStringBuilder(ConnectionString);
        var credentials = path + ".pgpass";
        var start = new ProcessStartInfo(config["Monitoring:PgDump"] ?? "pg_dump")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true,
        };
        foreach (var argument in new[] { "--no-password", "--format=custom", "--compress=0", "--file", path })
            start.ArgumentList.Add(argument);

        start.Environment.Remove("PGPASSWORD");
        start.Environment["PGHOST"] = connection.Host;
        start.Environment["PGPORT"] = connection.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        start.Environment["PGDATABASE"] = connection.Database ?? connection.Username;
        start.Environment["PGUSER"] = connection.Username;
        start.Environment["PGSSLMODE"] = connection.SslMode switch
        {
            SslMode.VerifyCA => "verify-ca",
            SslMode.VerifyFull => "verify-full",
            _ => connection.SslMode.ToString().ToLowerInvariant(),
        };
        if (connection.RootCertificate is { } certificate) start.Environment["PGSSLROOTCERT"] = certificate;
        if (connection.Password is { Length: > 0 } password)
        {
            start.Environment["PGPASSFILE"] = credentials;
            var options = new FileStreamOptions { Access = FileAccess.Write, Mode = FileMode.CreateNew, Share = FileShare.None };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            await using var file = new FileStream(credentials, options);
            await using var writer = new StreamWriter(file);
            await writer.WriteLineAsync(("*:*:*:*:" + password.Replace("\\", "\\\\").Replace(":", "\\:")).AsMemory(), token);
        }

        try
        {
            using var process = Process.Start(start) ?? throw new IOException("The database dump could not start.");
            var drain = process.StandardError.BaseStream.CopyToAsync(Stream.Null, CancellationToken.None);
            try { await process.WaitForExitAsync(token); }
            catch (OperationCanceledException)
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
                throw;
            }
            await drain;
            if (process.ExitCode != 0 || !File.Exists(path) || new FileInfo(path).Length == 0)
                throw new IOException($"The database dump failed with exit code {process.ExitCode}.");
            return "corleonmatch.dump";
        }
        finally { File.Delete(credentials); }
    }
}
