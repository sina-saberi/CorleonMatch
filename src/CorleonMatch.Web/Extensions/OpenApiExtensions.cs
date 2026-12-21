using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace CorleonMatch.Web.Extensions;

public static class OpenApiExtensions
{
    private const string CookieScheme = "cookieAuth";
    private const string CsrfScheme = "csrfToken";

    public static IServiceCollection AddApiContracts(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                var cookies = context.ApplicationServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>();
                document.Components.SecuritySchemes[CookieScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Cookie,
                    Name = cookies.Get(Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme).Cookie.Name,
                    Description = "Session cookie issued by login."
                };
                document.Components.SecuritySchemes[CsrfScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = "X-CSRF-TOKEN",
                    Description = "Fresh request token from GET /api/auth/csrf; requires the associated antiforgery cookie."
                };
                return Task.CompletedTask;
            });
            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var authenticated = !metadata.OfType<IAllowAnonymous>().Any()
                    && metadata.OfType<IAuthorizeData>().Any();
                var method = context.Description.HttpMethod;
                var unsafeMethod = method is not ("GET" or "HEAD" or "OPTIONS" or "TRACE");
                var requirement = new OpenApiSecurityRequirement();
                if (authenticated)
                    requirement.Add(new OpenApiSecuritySchemeReference(CookieScheme, context.Document), []);
                if (unsafeMethod)
                    requirement.Add(new OpenApiSecuritySchemeReference(CsrfScheme, context.Document), []);
                operation.Security = requirement.Count == 0 ? [] : [requirement];
                if (operation.OperationId is ("GetPlayerAvatar" or "DownloadLatestAgentRelease") && operation.Responses?.TryGetValue("200", out var imageResponse) == true &&
                    imageResponse.Content is { } imageContent)
                    foreach (var content in imageContent.Values)
                        content.Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" };
                return Task.CompletedTask;
            });
        });
        return services;
    }

    public static void MapApiDocumentation(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference().AllowAnonymous();
    }

    public static async Task ExportApiContractAsync(this WebApplication app, string path)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var provider = scope.ServiceProvider.GetRequiredKeyedService<IOpenApiDocumentProvider>("v1");
        var document = await provider.GetOpenApiDocumentAsync();
        await using var stream = File.Create(path);
        await using var writer = new StreamWriter(stream);
        document.SerializeAsV31(new OpenApiJsonWriter(writer));
        await writer.FlushAsync();
    }
}
