using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace Api.Hosting;

public static class CorsSetup
{
    // The web app and the API are on different origins of one site (two subdomains when deployed,
    // localhost:5173 and :7258 locally). Only the web app's origin may call with credentials, so the
    // session cookie (SameSite=Strict, same site) is sent and read by no one else.
    public static IServiceCollection AddWebAppCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<WebAppOptions>()
            .Bind(configuration.GetSection(WebAppOptions.SectionName))
            .Validate(options => options.AllowedOrigins.Length > 0,
                "Cors:AllowedOrigins is empty. Set the env var Cors__AllowedOrigins__0 to the web app's origin.")
            .ValidateOnStart();

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<WebAppOptions>>((cors, webApp) => cors.AddDefaultPolicy(policy => policy
                .WithOrigins(webApp.Value.AllowedOrigins)
                .AllowCredentials()
                .AllowAnyMethod()
                .AllowAnyHeader()));

        return services;
    }
}
