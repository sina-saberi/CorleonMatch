using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Application.Agent.Interfaces;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CorleonMatch.Infrastructure.Persistence;

internal static class DatabaseSetup
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Database:Provider"] ?? "PostgreSql";
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is required");

        if (provider.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
        }
        else if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<SqliteApplicationDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<ApplicationDbContext>(sp => sp.GetRequiredService<SqliteApplicationDbContext>());
        }
        else
        {
            throw new InvalidOperationException($"Unsupported database provider '{provider}'. Use PostgreSql or Sqlite.");
        }

        services.AddScoped<IAgentPlayerNames, AgentPlayerNames>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
        return services;
    }
}
