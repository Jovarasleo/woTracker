using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Api.Health;

public static class HealthResponseWriter
{
    private static readonly string Version =
        Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "unknown";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var environment = context.RequestServices.GetRequiredService<IHostEnvironment>();
        var showErrors = !environment.IsProduction();

        var body = new
        {
            status = report.Status.ToString(),
            environment = environment.EnvironmentName,
            version = Version,
            timestamp = DateTimeOffset.UtcNow,
            durationMs = Math.Round(report.TotalDuration.TotalMilliseconds),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds),
                    error = showErrors && entry.Value.Status != HealthStatus.Healthy
                        ? entry.Value.Exception?.Message ?? entry.Value.Description
                        : null,
                }),
        };

        context.Response.ContentType = "application/json";
        return context.Response.WriteAsJsonAsync(body, JsonOptions);
    }
}
