using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Api.Email;

public sealed class ResendEmailSender(HttpClient http, IOptions<EmailOptions> options) : IEmailSender
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task SendAsync(string to, string subject, string text, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync("emails", new
        {
            from = options.Value.From,
            to = new[] { to },
            reply_to = options.Value.ReplyTo,
            subject,
            text,
        }, JsonOptions, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            // Resend's body says what was wrong (e.g. an unverified domain); the status alone doesn't.
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Resend returned {(int)response.StatusCode}: {error}", null,
                response.StatusCode);
        }
    }
}
