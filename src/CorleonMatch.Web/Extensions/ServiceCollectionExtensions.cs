using Microsoft.AspNetCore.Mvc;

namespace CorleonMatch.Web.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        services.AddAuthorization();
        services.AddApiContracts();
        services.AddProblemDetails();
        services.AddCookieAuthenticationOptions();
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.HttpOnly = true;
        });
        return services;
    }
}
