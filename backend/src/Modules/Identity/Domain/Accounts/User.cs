using Unfollowers.Identity.Domain.Roles;

namespace Unfollowers.Identity.Domain.Accounts;

public enum UserStatus { Active = 1, Disabled = 2 }

public sealed class User
{
    public const int EmailMaxLength = 254;
    public const int DisplayNameMaxLength = 100;

    private readonly List<UserRole> _roles = [];
    private User() { }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = default!;
    public string NormalizedEmail { get; private set; } = default!;
    public string? DisplayName { get; private set; }
    public string PasswordHash { get; private set; } = default!;
    public UserStatus Status { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LockoutEnd { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<UserRole> Roles => _roles;

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    public static User Create(string email, string? displayName, string passwordHash, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Email = email.Trim(),
        NormalizedEmail = NormalizeEmail(email),
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
        PasswordHash = passwordHash,
        Status = UserStatus.Active,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public void UpdateProfile(string email, string? displayName, DateTimeOffset now)
    {
        Email = email.Trim();
        NormalizedEmail = NormalizeEmail(email);
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        UpdatedAt = now;
    }

    public void SetStatus(UserStatus status, DateTimeOffset now) { Status = status; UpdatedAt = now; }

    public void SetPasswordHash(string hash, DateTimeOffset now)
    {
        PasswordHash = hash; FailedLoginCount = 0; LockoutEnd = null; UpdatedAt = now;
    }

    public bool IsLockedOut(DateTimeOffset now) => LockoutEnd is { } end && end > now;

    /// <summary>Counts a failed password attempt; locks the account after <paramref name="maxFailures"/>.</summary>
    public void RegisterFailedLogin(DateTimeOffset now, int maxFailures, TimeSpan lockout)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxFailures) { LockoutEnd = now + lockout; FailedLoginCount = 0; }
    }

    public void RegisterSuccessfulLogin() { FailedLoginCount = 0; LockoutEnd = null; }

    public bool HasRole(Guid roleId) => _roles.Any(r => r.RoleId == roleId);

    public void SetRoles(IEnumerable<Guid> roleIds, DateTimeOffset now)
    {
        var wanted = roleIds.Distinct().ToHashSet();
        _roles.RemoveAll(r => !wanted.Contains(r.RoleId));
        foreach (var id in wanted.Where(id => !HasRole(id))) _roles.Add(new UserRole(Id, id));
        UpdatedAt = now;
    }
}

public sealed class UserRole
{
    private UserRole() { }
    public UserRole(Guid userId, Guid roleId) { UserId = userId; RoleId = roleId; }
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
}
