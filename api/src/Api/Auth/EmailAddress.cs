using System.Net.Mail;

namespace Api.Auth;

public static class EmailAddress
{
    // The longest address SMTP allows (RFC 5321).
    public const int MaxLength = 254;

    // Trimmed and lowercased, or null when it isn't a plain address within the limit.
    public static string? Normalize(string? email)
    {
        var normalized = email?.Trim().ToLowerInvariant();
        return normalized is { Length: > 0 and <= MaxLength }
               && MailAddress.TryCreate(normalized, out var address)
               && address.Address == normalized
            ? normalized
            : null;
    }
}
