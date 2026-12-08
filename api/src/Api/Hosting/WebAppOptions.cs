namespace Api.Hosting;

public sealed class WebAppOptions
{
    public const string SectionName = "Cors";

    // The web app's origins, e.g. https://wotracker.example.com, allowed to call the API with its cookie.
    public string[] AllowedOrigins { get; init; } = [];
}
