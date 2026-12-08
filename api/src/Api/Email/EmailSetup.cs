using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Api.Email;

public static class EmailSetup
{
    // Resend when Email:ApiKey is set. In Development without a key, emails go to the console.
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .Validate(options => HasApiKey(options) || environment.IsDevelopment(),
                "Email:ApiKey is empty. Set the env var Email__ApiKey.")
            .Validate(options => !HasApiKey(options) || MailAddress.TryCreate(options.From, out _),
                "Email:From must be an address like \"woTracker <login@your-domain>\". Set the env var Email__From.")
            .ValidateOnStart();

        services.AddHttpClient<ResendEmailSender>((provider, client) =>
        {
            client.BaseAddress = new Uri("https://api.resend.com/");
            client.DefaultRequestHeaders.Authorization =
                new("Bearer", provider.GetRequiredService<IOptions<EmailOptions>>().Value.ApiKey);
        });
        services.AddSingleton<ConsoleEmailSender>();
        services.AddTransient<IEmailSender>(provider =>
            HasApiKey(provider.GetRequiredService<IOptions<EmailOptions>>().Value)
                ? provider.GetRequiredService<ResendEmailSender>()
                : provider.GetRequiredService<ConsoleEmailSender>());

        return services;
    }

    private static bool HasApiKey(EmailOptions options) => !string.IsNullOrEmpty(options.ApiKey);
}
