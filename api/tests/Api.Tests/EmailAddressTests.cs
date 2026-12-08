using Api.Auth;

namespace Api.Tests;

public sealed class EmailAddressTests
{
    [Theory]
    [InlineData("  Me@Example.COM ", "me@example.com")]
    [InlineData("me@example.com", "me@example.com")]
    [InlineData("Me <me@example.com>", null)]
    [InlineData("not-an-email", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Normalize(string? input, string? expected) =>
        Assert.Equal(expected, EmailAddress.Normalize(input));

    [Fact]
    public void RejectsAddressesLongerThanTheLimit()
    {
        var domain = "@example.com";
        Assert.NotNull(EmailAddress.Normalize(new string('a', EmailAddress.MaxLength - domain.Length) + domain));
        Assert.Null(EmailAddress.Normalize(new string('a', EmailAddress.MaxLength - domain.Length + 1) + domain));
    }
}
