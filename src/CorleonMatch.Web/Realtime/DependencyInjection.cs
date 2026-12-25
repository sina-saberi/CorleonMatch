using CorleonMatch.Realtime.Contracts.Protocol;
using CorleonMatch.Web.Realtime.Authorization;
using CorleonMatch.Web.Realtime.Hubs;
using CorleonMatch.Web.Realtime.Services;
using Microsoft.AspNetCore.SignalR;

namespace CorleonMatch.Web.Realtime;

public static class DependencyInjection
{
    public static IServiceCollection AddRealtime(this IServiceCollection services)
    {
        services.AddSignalR(options => options.AddFilter<RealtimeSessionFilter>());
        services.AddSingleton<LivePlayerSnapshotStore>();
        services.AddSingleton<TournamentNotifications>();
        services.AddSingleton<CorleonMatch.Application.Tournaments.ITournamentChangeNotification>(sp => sp.GetRequiredService<TournamentNotifications>());
        services.AddSingleton<RemoteAgentOperations>();
        services.AddSingleton<CorleonMatch.Application.Agent.Operations.IRemoteAgentOperations>(
            provider => provider.GetRequiredService<RemoteAgentOperations>());
        return services;
    }

    public static void MapRealtime(this WebApplication app)
    {
        app.MapHub<AgentHub>(RealtimeProtocol.AgentHubPath, options => options.CloseOnAuthenticationExpiration = true);
        app.MapHub<TournamentsHub>(RealtimeProtocol.TournamentsHubPath, options => options.CloseOnAuthenticationExpiration = true);
        app.Map("/hubs/{**path}", () => Results.NotFound()).WithOrder(int.MaxValue - 1);
    }

    public static void UseRealtimeOriginCheck(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/hubs"))
            {
                var request = context.Request;
                var origin = request.Headers.Origin;
                if (request.Headers["Sec-Fetch-Site"] == "cross-site" ||
                    (origin.Count > 0 && (origin.Count != 1 ||
                     !string.Equals(origin[0], $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase))))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
            }
            await next(context);
        });
    }
}
