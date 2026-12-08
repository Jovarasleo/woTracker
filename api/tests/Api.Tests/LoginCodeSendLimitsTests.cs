using Api.Auth;

namespace Api.Tests;

public sealed class LoginCodeSendLimitsTests
{
    [Fact]
    public void LimitsEmailsPerAddress()
    {
        using var limits = new LoginCodeSendLimits();

        for (var i = 0; i < LoginCodeSendLimits.EmailsPerAddressPerHour; i++)
        {
            Assert.True(limits.TryAcquire("me@example.com"));
        }

        Assert.False(limits.TryAcquire("me@example.com"));
        Assert.True(limits.TryAcquire("someone-else@example.com"));
    }

    [Fact]
    public void LimitsEmailsPerDayAcrossAddresses()
    {
        using var limits = new LoginCodeSendLimits();

        for (var i = 0; i < LoginCodeSendLimits.EmailsPerDay; i++)
        {
            Assert.True(limits.TryAcquire($"user{i}@example.com"));
        }

        Assert.False(limits.TryAcquire("one-more@example.com"));
    }
}
