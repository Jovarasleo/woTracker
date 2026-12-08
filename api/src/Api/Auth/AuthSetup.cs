using System.Threading.RateLimiting;
using Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

namespace Api.Auth;

public static class AuthSetup
{
    internal const string StartPolicy = "auth-start";
    internal const string VerifyPolicy = "auth-verify";

    public static IServiceCollection AddSessionAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuthOptions>().Bind(configuration.GetSection(AuthOptions.SectionName));

        services.AddDataProtection()
            .SetApplicationName("woTracker")
            .PersistKeysToDbContext<AppDbContext>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "__Host-session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.Path = "/";
                options.ExpireTimeSpan = TimeSpan.FromDays(60);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);
                options.Events.OnValidatePrincipal = ValidateSessionAsync;
            });
        services.AddAuthorization();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(StartPolicy, context => PerIpAddress(context, permitsPerHour: 20));
            options.AddPolicy(VerifyPolicy, context => PerIpAddress(context, permitsPerHour: 60));
        });

        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.AddSingleton<LoginCodeEmail>();
        services.AddSingleton<LoginCodeSendLimits>();
        services.AddScoped<LoginCodeService>();
        services.AddScoped<SessionService>();

        return services;
    }

    // Order matters: the CSRF check rejects a request before it can touch the session, and rate limits
    // come after routing has picked the endpoint whose policy applies.
    public static IApplicationBuilder UseSessionAuth(this IApplicationBuilder app)
    {
        app.Use(RejectWithoutCsrfHeader);
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        return app;
    }

    // Browsers only let another origin send a custom header after a CORS check, and the API allows only
    // the web app's origin, so the header proves the request came from the app itself.
    private static async Task RejectWithoutCsrfHeader(HttpContext context, RequestDelegate next)
    {
        var method = context.Request.Method;
        var isSafe = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
        if (!isSafe && !context.Request.Headers.ContainsKey("X-Requested-With"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    }

    private static RateLimitPartition<string> PerIpAddress(HttpContext context, int permitsPerHour) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitsPerHour, Window = TimeSpan.FromHours(1) });

    private static Task SetStatus(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }

    private static async Task ValidateSessionAsync(CookieValidatePrincipalContext context)
    {
        var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionService>();
        if (context.Principal is not null
            && await sessions.IsCurrentAsync(context.Principal, context.HttpContext.RequestAborted))
        {
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync();
    }
}
