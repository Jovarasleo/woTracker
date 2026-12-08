using System.Security.Claims;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Api.Auth;

public static class AuthEndpoints
{
    private sealed record StartRequest(string? Email, string? Language);
    private sealed record VerifyRequest(string? Email, string? Code);
    private sealed record GoogleRequest(string? IdToken);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var googleClientId = app.ServiceProvider.GetRequiredService<IOptions<AuthOptions>>().Value.GoogleClientId;
        var auth = app.MapGroup("/auth");
        auth.MapPost("/email/start", StartAsync).RequireRateLimiting(AuthSetup.StartPolicy);
        auth.MapPost("/email/verify", VerifyAsync).RequireRateLimiting(AuthSetup.VerifyPolicy);
        auth.MapPost("/signout", (HttpContext context) => context.SignOutAsync());
        auth.MapPost("/signout-everywhere", (HttpContext context, SessionService sessions,
                CancellationToken cancellationToken) => sessions.SignOutEverywhereAsync(context, cancellationToken))
            .RequireAuthorization();
        auth.MapGet("/me", (ClaimsPrincipal user) => new { email = user.FindFirstValue(ClaimTypes.Email) })
            .RequireAuthorization();

        if (!string.IsNullOrEmpty(googleClientId))
        {
            auth.MapPost("/google", (GoogleRequest request, HttpContext context, SessionService sessions,
                    CancellationToken cancellationToken) =>
                    GoogleAsync(request, googleClientId, context, sessions, cancellationToken))
                .RequireRateLimiting(AuthSetup.VerifyPolicy);
        }
    }

    // Answers the same whether or not the email has an account, so it can't be used to find accounts.
    private static async Task<IResult> StartAsync(StartRequest request, LoginCodeService loginCodes,
        CancellationToken cancellationToken)
    {
        var email = EmailAddress.Normalize(request.Email);
        if (email is null)
        {
            return Results.BadRequest();
        }

        var result = await loginCodes.SendAsync(email, request.Language ?? LoginCodeEmail.DefaultLanguage, cancellationToken);
        return result switch
        {
            LoginCodeService.SendResult.Sent => Results.NoContent(),
            LoginCodeService.SendResult.Limited => Results.StatusCode(StatusCodes.Status429TooManyRequests),
            _ => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        };
    }

    private static async Task<IResult> VerifyAsync(VerifyRequest request, HttpContext context,
        LoginCodeService loginCodes, SessionService sessions, CancellationToken cancellationToken)
    {
        var email = EmailAddress.Normalize(request.Email);
        if (email is null || request.Code?.Trim() is not { Length: 6 } code)
        {
            return Results.BadRequest();
        }

        if (!await loginCodes.VerifyAsync(email, code, cancellationToken))
        {
            return Results.Unauthorized();
        }

        await sessions.SignInAsync(context, email, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> GoogleAsync(GoogleRequest request, string clientId, HttpContext context,
        SessionService sessions, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.IdToken))
        {
            return Results.BadRequest();
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });
        }
        catch (InvalidJwtException)
        {
            return Results.Unauthorized();
        }
        catch (HttpRequestException)
        {
            // Google's signing keys couldn't be downloaded; the token may well be valid.
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var email = EmailAddress.Normalize(payload.Email);
        if (!payload.EmailVerified || email is null)
        {
            return Results.Unauthorized();
        }

        await sessions.SignInAsync(context, email, cancellationToken);
        return Results.NoContent();
    }
}
