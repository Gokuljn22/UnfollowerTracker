using Microsoft.EntityFrameworkCore;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Infrastructure.Persistence;

public sealed class BootstrapAdminOptions
{
    public const string Section = "Identity:BootstrapAdmin";
    public string? Email { get; set; }
    public string? Password { get; set; }
}

/// <summary>Idempotent: ensures system roles exist and, only if configured and no Admin exists, creates the first Admin.</summary>
public sealed class IdentitySeeder(IdentityDbContext db, Application.Abstractions.IPasswordHasher hasher, IClock clock)
{
    public async Task SeedAsync(BootstrapAdminOptions bootstrap, CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        foreach (var (name, desc) in new[] { (SystemRoles.Admin, "Full access to user and role management."), (SystemRoles.User, "Standard application user.") })
        {
            var n = Role.Normalize(name);
            if (!await db.Roles.AnyAsync(r => r.NormalizedName == n, ct)) db.Roles.Add(Role.Create(name, desc, isSystem: true, now));
        }
        await db.SaveChangesAsync(ct);

        if (string.IsNullOrWhiteSpace(bootstrap.Email) || string.IsNullOrEmpty(bootstrap.Password)) return;
        var admin = await db.Roles.FirstAsync(r => r.NormalizedName == Role.Normalize(SystemRoles.Admin), ct);
        if (await db.UserRoles.AnyAsync(ur => ur.RoleId == admin.Id, ct)) return;      // an Admin already exists
        var email = bootstrap.Email.Trim();
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == User.NormalizeEmail(email), ct)) return;
        var user = User.Create(email, "Administrator", hasher.Hash(bootstrap.Password), now);
        var userRole = await db.Roles.FirstAsync(r => r.NormalizedName == Role.Normalize(SystemRoles.User), ct);
        user.SetRoles([admin.Id, userRole.Id], now);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
    }
}
