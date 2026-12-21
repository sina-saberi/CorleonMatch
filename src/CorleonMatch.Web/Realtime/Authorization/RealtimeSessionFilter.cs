using CorleonMatch.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

namespace CorleonMatch.Web.Realtime.Authorization;

public sealed class RealtimeSessionFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocation,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var caller = invocation.Context;
        var principal = caller.User;
        var signIn = invocation.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        if (principal is null || await signIn.ValidateSecurityStampAsync(principal) is not { IsDisabled: false, MustChangePassword: false })
        {
            caller.Abort();
            throw new HubException("Session expired.");
        }

        var accessor = invocation.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var previous = accessor.HttpContext;
        var context = caller.GetHttpContext();
        if (previous != context) accessor.HttpContext = context;
        try { return await next(invocation); }
        finally { if (previous != context) accessor.HttpContext = previous; }
    }
}
