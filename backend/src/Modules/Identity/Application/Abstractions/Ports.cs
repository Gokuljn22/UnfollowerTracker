using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.Identity.Domain.Sessions;

namespace Unfollowers.Identity.Application.Abstractions;

public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken ct); }

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);              // with roles, tracked
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct); // with roles, tracked
    Task<bool> EmailExistsAsync(string normalizedEmail, Guid? exceptUserId, CancellationToken ct);
    /// <summary>Keyset page ordered by NormalizedEmail; <paramref name="afterEmail"/> is the last NormalizedEmail seen.</summary>
    Task<IReadOnlyList<User>> ListAsync(string? afterEmail, int take, string? search, CancellationToken ct);
    Task<int> CountInRoleAsync(Guid roleId, CancellationToken ct);
    Task<int> CountActiveInRoleAsync(Guid roleId, CancellationToken ct);
    void Add(User user);
    void Remove(User user);
}

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Role?> GetByNameAsync(string name, CancellationToken ct);
    Task<IReadOnlyList<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<Role>> ListAsync(CancellationToken ct);
    Task<bool> NameExistsAsync(string name, Guid? exceptRoleId, CancellationToken ct);
    Task<int> UserCountAsync(Guid roleId, CancellationToken ct);
    void Add(Role role);
    void Remove(Role role);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(byte[] hash, CancellationToken ct);
    Task<RefreshToken?> GetLatestUnusedInSessionAsync(Guid sessionId, CancellationToken ct);
    Task RevokeSessionAsync(Guid sessionId, DateTimeOffset now, CancellationToken ct);
    Task RevokeAllForUserAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    Task DeleteAllForUserAsync(Guid userId, CancellationToken ct);
    void Add(RefreshToken token);
}

public interface IPasswordHasher
{
    string Hash(string password);
    /// <returns>Valid, and whether the hash should be upgraded.</returns>
    (bool Valid, bool NeedsRehash) Verify(string hash, string password);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user, IReadOnlyCollection<string> roleNames, Guid sessionId);
    /// <summary>Returns a new random opaque refresh token and its hash.</summary>
    (string Token, byte[] Hash) CreateRefreshToken();
    byte[] HashRefreshToken(string token);
}

public sealed class IdentitySettings
{
    public int MaxFailedLogins { get; init; } = 5;
    public TimeSpan LockoutDuration { get; init; } = TimeSpan.FromMinutes(15);
    public TimeSpan RefreshIdleLifetime { get; init; } = TimeSpan.FromDays(30);
    public TimeSpan RefreshAbsoluteLifetime { get; init; } = TimeSpan.FromDays(90);
    /// <summary>Window in which a just-rotated token presented again by the same device is treated as a lost response.</summary>
    public TimeSpan RefreshReplayWindow { get; init; } = TimeSpan.FromSeconds(60);
    public int MinPasswordLength { get; init; } = 10;
}
