using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Api.Email;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

// Runs against the Postgres in appsettings.Development.json; each test uses a fresh example.com address.
public sealed class AuthTests(AuthTests.Factory factory) : IClassFixture<AuthTests.Factory>
{
    public sealed class Factory : WebApplicationFactory<Program>
    {
        public const string WebAppOrigin = "https://wotracker.example.com";

        public CapturingEmailSender Emails { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
            .UseSetting("Email:ApiKey", "") // ignore a real key in the developer's user-secrets
            .UseSetting("Cors:AllowedOrigins:0", WebAppOrigin)
            .ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }

    public sealed class CapturingEmailSender : IEmailSender
    {
        public ConcurrentDictionary<string, string> Codes { get; } = new();

        public Task SendAsync(string to, string subject, string text, CancellationToken cancellationToken)
        {
            Codes[to] = Regex.Match(subject, @"\d{6}").Value;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task EmailCodeSignsInOnceAndSignOutEndsTheSession()
    {
        var client = CreateClient();
        var email = NewEmail();
        var code = await StartAsync(client, email);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await VerifyAsync(client, email, code)).StatusCode);

        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal(email, me.GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await VerifyAsync(CreateClient(), email, code)).StatusCode);

        await client.PostAsync("/api/auth/signout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task CodeStopsWorkingAfterFiveWrongTries()
    {
        var client = CreateClient();
        var email = NewEmail();
        var code = await StartAsync(client, email);
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await VerifyAsync(client, email, wrong)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await VerifyAsync(client, email, code)).StatusCode);
    }

    [Fact]
    public async Task SignOutEverywhereEndsOtherDevicesSessions()
    {
        var phone = CreateClient();
        var email = NewEmail();
        var verify = await VerifyAsync(phone, email, await StartAsync(phone, email));
        var sessionCookie = verify.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        var laptop = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        laptop.DefaultRequestHeaders.Add("Cookie", sessionCookie);
        Assert.Equal(HttpStatusCode.OK, (await laptop.GetAsync("/api/auth/me")).StatusCode);

        await phone.PostAsync("/api/auth/signout-everywhere", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetAsync("/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData(Factory.WebAppOrigin, true)]
    [InlineData("https://evil.example.org", false)]
    public async Task OnlyTheWebAppMayCallWithItsCookie(string origin, bool allowed)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/auth/email/verify");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,x-requested-with");

        var response = await client.SendAsync(preflight);

        Assert.Equal(allowed, response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins)
                              && origins.Single() == origin);
        Assert.Equal(allowed, response.Headers.TryGetValues("Access-Control-Allow-Credentials", out var credentials)
                              && credentials.Single() == "true");
    }

    [Fact]
    public async Task PostWithoutCsrfHeaderIsRejected()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        var response = await client.PostAsJsonAsync("/api/auth/email/start", new { email = NewEmail() });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private HttpClient CreateClient()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Requested-With", "fetch");
        return client;
    }

    private static string NewEmail() => $"test-{Guid.NewGuid():N}@example.com";

    private async Task<string> StartAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/email/start", new { email });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return factory.Emails.Codes[email];
    }

    private static Task<HttpResponseMessage> VerifyAsync(HttpClient client, string email, string code) =>
        client.PostAsJsonAsync("/api/auth/email/verify", new { email, code });
}
