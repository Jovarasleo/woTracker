using System.Globalization;
using Api.Auth;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Api.Tests;

public sealed class LoginCodeEmailTests
{
    private static readonly LoginCodeEmail Email = new(new StringLocalizer<LoginCodeEmail>(
        new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }),
            NullLoggerFactory.Instance)));

    [Fact]
    public void ComposesEnglish()
    {
        var (subject, text) = Email.Compose("123456", "en");

        Assert.Equal("123456 is your woTracker code", subject);
        Assert.Equal("Your sign-in code is 123456. It expires in 5 minutes.", text);
    }

    [Fact]
    public void ComposesLithuanian()
    {
        var (subject, text) = Email.Compose("123456", "lt");

        Assert.Equal("123456 – jūsų woTracker kodas", subject);
        Assert.Equal("Jūsų prisijungimo kodas: 123456. Jis galioja 5 minutes.", text);
    }

    [Fact]
    public void FallsBackToEnglishAndLeavesTheCultureAlone()
    {
        var before = CultureInfo.CurrentUICulture;

        Assert.Equal("123456 is your woTracker code", Email.Compose("123456", "xx-not-a-language").Subject);
        Assert.Equal(before, CultureInfo.CurrentUICulture);
    }
}
