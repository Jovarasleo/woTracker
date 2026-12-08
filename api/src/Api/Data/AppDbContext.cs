using Api.Auth;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<LoginCode> LoginCodes => Set<LoginCode>();

    // Keys that encrypt the session cookie; kept here so a redeploy doesn't sign everyone out.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.Email).HasMaxLength(EmailAddress.MaxLength);
        });

        modelBuilder.Entity<LoginCode>(code =>
        {
            code.HasKey(c => c.Email);
            code.Property(c => c.Email).HasMaxLength(EmailAddress.MaxLength);
            code.Property(c => c.Version).IsRowVersion();
        });
    }
}
