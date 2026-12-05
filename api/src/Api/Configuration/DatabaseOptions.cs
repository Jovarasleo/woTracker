using Npgsql;

namespace Api.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string Host { get; init; } = "";
    public int Port { get; init; } = 5432;
    public string Name { get; init; } = "";
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";

    public static DatabaseOptions Load(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Host)) missing.Add(nameof(Host));
        if (string.IsNullOrWhiteSpace(options.Name)) missing.Add(nameof(Name));
        if (string.IsNullOrWhiteSpace(options.Username)) missing.Add(nameof(Username));
        if (string.IsNullOrWhiteSpace(options.Password)) missing.Add(nameof(Password));

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                "Missing database settings: " +
                string.Join(", ", missing.Select(key => $"{SectionName}:{key} (env var {SectionName}__{key})")));
        }

        return options;
    }

    public string ToConnectionString() => new NpgsqlConnectionStringBuilder
    {
        Host = Host,
        Port = Port,
        Database = Name,
        Username = Username,
        Password = Password,
    }.ConnectionString;
}
