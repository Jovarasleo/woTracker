namespace Api.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    // Resend API key. Without one, Development writes emails to the console instead.
    public string? ApiKey { get; init; }

    // "woTracker <login@your-domain>", on the domain verified in Resend.
    public string? From { get; init; }

    public string? ReplyTo { get; init; }
}
