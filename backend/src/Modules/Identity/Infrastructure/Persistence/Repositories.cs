using Microsoft.EntityFrameworkCore;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.Identity.Domain.Sessions;

namespace Unfollowers.Identity.Infrastructure.Persistence;

internal sealed class UserRepository(IdentityDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public Task<bool> EmailExistsAsync(string normalizedEmail, Guid? exceptUserId, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail && (exceptUserId == null || u.Id != exceptUserId), ct);

    public async Task<IReadOnlyList<User>> ListAsync(string? afterEmail, int take, string? search, CancellationToken ct)
    {
        IQueryable<User> q = db.Users.AsNoTracking().Include(u => u.Roles);
        if (afterEmail is not null) q = q.Where(u => string.Compare(u.NormalizedEmail, afterEmail) > 0);
        if (search is not null)
        {
            var s = User.NormalizeEmail(search);
            q = q.Where(u => u.NormalizedEmail.Contains(s) || (u.DisplayName != null && u.DisplayName.ToUpper().Contains(s)));
        }
        return await q.OrderBy(u => u.NormalizedEmail).Take(take).ToListAsync(ct);
    }

    public Task<int> CountInRoleAsync(Guid roleId, CancellationToken ct) =>
        db.UserRoles.CountAsync(r => r.RoleId == roleId, ct);

    public Task<int> CountActiveInRoleAsync(Guid roleId, CancellationToken ct) =>
        db.Users.CountAsync(u => u.Status == UserStatus.Active && u.Roles.Any(r => r.RoleId == roleId), ct);

    public void Add(User user) => db.Users.Add(user);
    public void Remove(User user) => db.Users.Remove(user);
}

internal sealed class RoleRepository(IdentityDbContext db) : IRoleRepository
{
    public Task<Role?> GetByIdAsync(Guid id, CancellationToken ct) => db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct);
    public Task<Role?> GetByNameAsync(string name, CancellationToken ct) { var n = Role.Normalize(name); return db.Roles.FirstOrDefaultAsync(r => r.NormalizedName == n, ct); }
    public async Task<IReadOnlyList<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        ids.Count == 0 ? [] : await db.Roles.Where(r => ids.Contains(r.Id)).ToListAsync(ct);
    public async Task<IReadOnlyList<Role>> ListAsync(CancellationToken ct) => await db.Roles.AsNoTracking().OrderBy(r => r.NormalizedName).ToListAsync(ct);
    public Task<bool> NameExistsAsync(string name, Guid? exceptRoleId, CancellationToken ct) { var n = Role.Normalize(name); return db.Roles.AnyAsync(r => r.NormalizedName == n && (exceptRoleId == null || r.Id != exceptRoleId), ct); }
    public Task<int> UserCountAsync(Guid roleId, CancellationToken ct) => db.UserRoles.CountAsync(x => x.RoleId == roleId, ct);
    public void Add(Role role) => db.Roles.Add(role);
    public void Remove(Role role) => db.Roles.Remove(role);
}

internal sealed class RefreshTokenRepository(IdentityDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(byte[] hash, CancellationToken ct) => db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

    public Task<RefreshToken?> GetLatestUnusedInSessionAsync(Guid sessionId, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.SessionId == sessionId && t.UsedAt == null && t.RevokedAt == null).OrderByDescending(t => t.CreatedAt).FirstOrDefaultAsync(ct);

    public async Task RevokeSessionAsync(Guid sessionId, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var t in await db.RefreshTokens.Where(t => t.SessionId == sessionId && t.RevokedAt == null).ToListAsync(ct)) t.Revoke(now);
    }

    public async Task RevokeAllForUserAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var t in await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(ct)) t.Revoke(now);
    }

    public async Task DeleteAllForUserAsync(Guid userId, CancellationToken ct) =>
        db.RefreshTokens.RemoveRange(await db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync(ct));

    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);
}
