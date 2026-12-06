using CorleonMatch.Application.Authentication;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace CorleonMatch.Application;

public static class DependencyInjection
{
    public static IHostBuilder AddApplication(this IHostBuilder host) =>
        host.UseWolverine(options =>
        {
            options.Discovery.IncludeAssembly(typeof(DependencyInjection).Assembly);

            // Identity and EF Core use scoped framework factories that cannot be inlined.
            options.CodeGeneration.AlwaysUseServiceLocationFor<IAuthenticationService>();
        });
}