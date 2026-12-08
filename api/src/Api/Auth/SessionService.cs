using System.Security.Claims;
using Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Api.Auth;

public sealed class SessionService(AppDbContext db)
{
    private const string SessionVersionClaim = "session_version";

    public async Task SignInAsync(HttpContext context, string email, CancellationToken cancellationToken)
    {
        var user = await FindOrCreateUserAsync(email, cancellationToken);
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(SessionVersionClaim, user.SessionVersion.ToString()),
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        await context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
    }

    public async Task SignOutEverywhereAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.SessionVersion, u => u.SessionVersion + 1),
                cancellationToken);

        await context.SignOutAsync();
    }

    public async Task<bool> IsCurrentAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return false;
        }

        var currentVersion = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => (int?)u.SessionVersion)
            .SingleOrDefaultAsync(cancellationToken);
        return currentVersion?.ToString() == principal.FindFirstValue(SessionVersionClaim);
    }

    private async Task<User> FindOrCreateUserAsync(string email, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is not null)
        {
            return user;
        }

        user = new User { Email = email, CreatedAt = DateTime.UtcNow };
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return user;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // A parallel sign-in created the account first.
            db.Entry(user).State = EntityState.Detached;
            return await db.Users.SingleAsync(u => u.Email == email, cancellationToken);
        }
    }
}
