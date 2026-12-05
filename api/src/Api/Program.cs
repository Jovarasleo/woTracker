using Api.Configuration;
using Api.Health;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Settings come from appsettings.json, then appsettings.{ASPNETCORE_ENVIRONMENT}.json, then
// user-secrets (local only), then environment variables (Coolify), each overriding the previous.
// An env var maps to a key by replacing ":" with "__", e.g. Database__Password -> Database:Password.

// Database: defaults in appsettings.json; host and password from env vars on Coolify.
var database = DatabaseOptions.Load(builder.Configuration);
builder.Services.AddNpgsqlDataSource(database.ToConnectionString());

// CORS: the web app calls the API from another origin.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins is empty. Set the env var Cors__AllowedOrigins__0 to the web app's origin.");
}

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyMethod()
    .AllowAnyHeader()));

// Behind Cloudflare + Coolify's Traefik, TLS ends at the proxy and the container receives plain
// HTTP. Trust X-Forwarded-* so the app sees the real scheme and client IP. The container is only
// reachable through Traefik on the Docker network, so any proxy address is accepted.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", timeout: TimeSpan.FromSeconds(5));

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseCors();

if (!app.Environment.IsProduction())
{
    app.MapOpenApi();
}

// GET /health returns 200 when everything is healthy and 503 otherwise, with a JSON body either way.
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthResponseWriter.WriteAsync,
});

app.Run();
