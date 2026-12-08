using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace Api.Hosting;

public static class CorsSetup
{
    // The web app and the API are on different subdomains of one site. Only the web app's origin may call
    // with credentials, so the session cookie (SameSite=Strict, same site) is sent and read by no one else.
    // Locally Vite proxies /api, so Development needs no origins.
    public static IServiceCollection AddWebAppCors(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<WebAppOptions>()
            .Bind(configuration.GetSection(WebAppOptions.SectionName))
            .Validate(options => options.AllowedOrigins.Length > 0 || environment.IsDevelopment(),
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
