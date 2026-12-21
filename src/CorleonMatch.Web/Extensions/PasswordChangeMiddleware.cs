using CorleonMatch.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace CorleonMatch.Web.Extensions;

internal sealed class PasswordChangeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, SignInManager<ApplicationUser> signIn)
    {
        var endpoint = context.GetEndpoint();
        if (context.User.Identity?.IsAuthenticated == true && endpoint?.Metadata.GetMetadata<IAuthorizeData>() is not null &&
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
        {
            var user = await signIn.ValidateSecurityStampAsync(context.User);
            if (user is null || user.IsDisabled)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var route = endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;
            if (user.MustChangePassword && route is not ("GetCurrentUser" or "Logout" or "ChangeTemporaryPassword"))
            {
                await Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Change your temporary password to continue.")
                    .ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }
}
