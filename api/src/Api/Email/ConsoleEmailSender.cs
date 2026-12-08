namespace Api.Email;

public sealed class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string text, CancellationToken cancellationToken)
    {
        logger.LogWarning("Email to {To}: {Subject}\n{Text}", to, subject, text);
        return Task.CompletedTask;
    }
}
