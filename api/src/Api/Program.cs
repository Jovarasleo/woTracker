using Api.Auth;
using Api.Data;
using Api.Email;
using Api.Health;
using Api.Hosting;

var builder = WebApplication.CreateBuilder(args);

// Settings come from appsettings.json, then appsettings.{ASPNETCORE_ENVIRONMENT}.json, then
// user-secrets (local only), then environment variables (Coolify), each overriding the previous.
// An env var maps to a key by replacing ":" with "__", e.g. Database__Password -> Database:Password.
// Each part validates its own settings at startup and names the env var that's missing.
builder.Services
    .AddDatabase(builder.Configuration)
    .AddProxyForwarding()
    .AddWebAppCors(builder.Configuration, builder.Environment)
    .AddSessionAuth(builder.Configuration)
    .AddEmail(builder.Configuration, builder.Environment)
    .AddHealth()
    .AddOpenApi();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseCors();
app.UseSessionAuth();

if (!app.Environment.IsProduction())
{
    app.MapOpenApi();
}

app.MapHealth();

app.MapGroup("/api").MapAuthEndpoints();

await app.MigrateDatabaseAsync();

app.Run();
