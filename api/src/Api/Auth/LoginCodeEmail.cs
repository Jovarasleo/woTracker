using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Api.Auth;

// The sign-in code email. Its text is in Resources/Auth/LoginCodeEmail.{language}.resx; English is
// the file without a language and the fallback for any text missing from another language.
public sealed class LoginCodeEmail(IStringLocalizer<LoginCodeEmail> localizer)
{
    public const string DefaultLanguage = "en";

    // Languages with a resource file; the web app's languages (web/src/i18n).
    private static readonly IReadOnlySet<string> Languages = new HashSet<string> { DefaultLanguage, "lt" };

    public (string Subject, string Text) Compose(string code, string language)
    {
        // The localizer reads the current UI culture; restore it so the request's culture is untouched.
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture =
            CultureInfo.GetCultureInfo(Languages.Contains(language) ? language : DefaultLanguage);
        try
        {
            return (localizer["Subject", code], localizer["Body", code]);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
