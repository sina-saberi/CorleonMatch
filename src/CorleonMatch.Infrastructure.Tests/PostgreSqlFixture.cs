using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private static readonly SemaphoreSlim MigrationGate = new(1,1);
    private readonly string _connectionString;

    public PostgreSqlFixture()
    {
        var connectionString = Environment.GetEnvironmentVariable("CORLEONMATCH_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Set CORLEONMATCH_TEST_CONNECTION to a dedicated local *_test PostgreSQL database.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.Host, "localhost", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(builder.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(builder.Host, "::1", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Integration tests are restricted to local PostgreSQL.");

        if (builder.Database?.EndsWith("_test", StringComparison.OrdinalIgnoreCase) != true)
            throw new InvalidOperationException("Integration tests require a database name ending in _test.");

        _connectionString = builder.ConnectionString;
    }

    public string ConnectionString => _connectionString;

    public async Task InitializeAsync()
    {
        await MigrationGate.WaitAsync();
        try
        {
            await using var db = CreateContext();
            await db.Database.MigrateAsync();
        }
        finally { MigrationGate.Release(); }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_connectionString)
            .EnableDetailedErrors()
            .Options;
        return new ApplicationDbContext(options);
    }
}
