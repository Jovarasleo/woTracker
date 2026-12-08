namespace Api.Auth;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    // OAuth client ID from Google Cloud. Google sign-in is off while it's empty.
    public string? GoogleClientId { get; init; }
}
