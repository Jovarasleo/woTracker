namespace Api.Auth;

public sealed class LoginCode
{
    public required string Email { get; init; }
    public required byte[] CodeHash { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }

    // Postgres xmin: two requests changing the same row can't both save.
    public uint Version { get; private set; }
}
