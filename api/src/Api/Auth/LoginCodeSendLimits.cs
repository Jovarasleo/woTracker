using System.Threading.RateLimiting;

namespace Api.Auth;

// shortcut: kept in memory, so limits reset on restart and aren't shared between instances; move them
// to the database if the API runs on more than one instance.
public sealed class LoginCodeSendLimits : IDisposable
{
    // Resend's free plan sends about 100 emails a day; past that, every sign-in would fail anyway.
    public const int EmailsPerDay = 100;
    public const int EmailsPerAddressPerHour = 5;

    private readonly FixedWindowRateLimiter daily = new(new FixedWindowRateLimiterOptions
    {
        PermitLimit = EmailsPerDay,
        Window = TimeSpan.FromDays(1),
    });

    private readonly PartitionedRateLimiter<string> perAddress = PartitionedRateLimiter.Create<string, string>(
        email => RateLimitPartition.GetFixedWindowLimiter(email, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = EmailsPerAddressPerHour,
            Window = TimeSpan.FromHours(1),
        }));

    public bool TryAcquire(string email)
    {
        using var addressLease = perAddress.AttemptAcquire(email);
        if (!addressLease.IsAcquired)
        {
            return false;
        }

        using var dailyLease = daily.AttemptAcquire();
        return dailyLease.IsAcquired;
    }

    public void Dispose()
    {
        daily.Dispose();
        perAddress.Dispose();
    }
}
