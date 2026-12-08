namespace Api.Auth;

public sealed class User
{
    public Guid Id { get; init; }
    public required string Email { get; init; }

    // Raised by "sign out everywhere"; cookies carrying an older value stop working.
    public int SessionVersion { get; init; }
    public DateTime CreatedAt { get; init; }
}
