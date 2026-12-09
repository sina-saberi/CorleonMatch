using CorleonMatch.Infrastructure.Authentication;

namespace CorleonMatch.Web.Extensions;

public static class WebApplicationExtensions
{
    public static async Task InitializeDatabaseAsync(this WebApplication app, string[] args)
    {
        if (!args.Contains("--skip-initialize")) await IdentitySetup.InitializeAsync(
            app.Services, 
            app.Configuration
        );
    }

    public static WebApplication ConfigureMiddleware(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseDefaultFiles();
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/game-dependencies"))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            await next(context);
        });
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static void MapSpaFallback(this WebApplication app)
    {
        app.Map("/api/{**path}", () => Results.NotFound()).WithOrder(int.MaxValue - 1);
        app.MapFallbackToFile("index.html");
    }
}
