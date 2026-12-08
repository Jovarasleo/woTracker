using System.ComponentModel.DataAnnotations;
using Npgsql;

namespace Api.Data;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required(ErrorMessage = "Database:Host is empty. Set the env var Database__Host.")]
    public string Host { get; init; } = "";

    public int Port { get; init; } = 5432;

    [Required(ErrorMessage = "Database:Name is empty. Set the env var Database__Name.")]
    public string Name { get; init; } = "";

    [Required(ErrorMessage = "Database:Username is empty. Set the env var Database__Username.")]
    public string Username { get; init; } = "";

    [Required(ErrorMessage = "Database:Password is empty. Set the env var Database__Password.")]
    public string Password { get; init; } = "";

    public string ToConnectionString() => new NpgsqlConnectionStringBuilder
    {
        Host = Host,
        Port = Port,
        Database = Name,
        Username = Username,
        Password = Password,
    }.ConnectionString;
}
