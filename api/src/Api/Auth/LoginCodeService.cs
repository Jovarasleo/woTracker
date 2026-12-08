using System.Security.Cryptography;
using System.Text;
using Api.Data;
using Api.Email;
using Microsoft.EntityFrameworkCore;

namespace Api.Auth;

public sealed class LoginCodeService(
    AppDbContext db,
    IEmailSender emailSender,
    LoginCodeEmail loginCodeEmail,
    LoginCodeSendLimits sendLimits,
    ILogger<LoginCodeService> logger)
{
    public enum SendResult
    {
        Sent,
        Limited,
        Failed,
    }

    private const int MaxAttempts = 5;
    private const int MaxSaveTries = 3;
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);

    // A code sent less than a minute ago counts as sent, so the caller answers the same either way.
    public async Task<SendResult> SendAsync(string email, string language, CancellationToken cancellationToken)
    {
        var code = await CreateAsync(email, cancellationToken);
        if (code is null)
        {
            return SendResult.Sent;
        }

        if (!sendLimits.TryAcquire(email))
        {
            await DeleteAsync(email);
            return SendResult.Limited;
        }

        try
        {
            var (subject, text) = loginCodeEmail.Compose(code, language);
            await emailSender.SendAsync(email, subject, text, cancellationToken);
            return SendResult.Sent;
        }
        // A cancelled request isn't a failed send: the email may still arrive, so its code must keep working.
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Sending a sign-in code failed.");

            // Drop the unsent code so the resend delay doesn't block a retry.
            await DeleteAsync(email);
            return SendResult.Failed;
        }
    }

    // Counts the attempt before comparing, so parallel guesses can't get past the limit.
    public async Task<bool> VerifyAsync(string email, string code, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var counted = await db.LoginCodes
            .Where(c => c.Email == email && c.ExpiresAt > now && c.Attempts < MaxAttempts)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Attempts, c => c.Attempts + 1), cancellationToken);
        if (counted == 0)
        {
            return false;
        }

        var storedHash = await db.LoginCodes
            .Where(c => c.Email == email)
            .Select(c => c.CodeHash)
            .SingleOrDefaultAsync(cancellationToken);
        if (storedHash is null || !CryptographicOperations.FixedTimeEquals(storedHash, Hash(code)))
        {
            return false;
        }

        // Single use: only the request that deletes the code signs in.
        return await db.LoginCodes.Where(c => c.Email == email).ExecuteDeleteAsync(cancellationToken) == 1;
    }

    // The row can change between reading and saving it (a verify counting an attempt, another send),
    // so a changed row is read again and the decision made afresh.
    private async Task<string?> CreateAsync(string email, CancellationToken cancellationToken)
    {
        for (var tries = 1; ; tries++)
        {
            try
            {
                return await TryCreateAsync(email, cancellationToken);
            }
            catch (DbUpdateConcurrencyException) when (tries < MaxSaveTries)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    // Null when a code was sent less than a minute ago, including by a parallel request.
    private async Task<string?> TryCreateAsync(string email, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var loginCode = await db.LoginCodes.FindAsync([email], cancellationToken);
        if (loginCode is not null && loginCode.CreatedAt > now - ResendDelay)
        {
            return null;
        }

        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        if (loginCode is null)
        {
            loginCode = new LoginCode { Email = email, CodeHash = [] };
            db.LoginCodes.Add(loginCode);
        }

        loginCode.CodeHash = Hash(code);
        loginCode.CreatedAt = now;
        loginCode.ExpiresAt = now + Lifetime;
        loginCode.Attempts = 0;

        // shortcut: expired codes stay until that email starts again; add a cleanup job if the table grows.
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return null;
        }

        return code;
    }

    private Task DeleteAsync(string email) =>
        db.LoginCodes.Where(c => c.Email == email).ExecuteDeleteAsync(CancellationToken.None);

    private static byte[] Hash(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));
}
