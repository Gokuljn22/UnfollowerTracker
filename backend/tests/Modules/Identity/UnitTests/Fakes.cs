using System.Security.Cryptography;
using System.Text;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.Identity.Domain.Sessions;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.UnitTests;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    public void Advance(TimeSpan t) => UtcNow += t;
}

public sealed class FakeStore : IUserRepository, IRoleRepository, IRefreshTokenRepository, IUnitOfWork
{
    public List<User> Users { get; } = [];
    public List<Role> Roles { get; } = [];
    public List<RefreshToken> Tokens { get; } = [];
    public int Saves { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken ct) { Saves++; return Task.FromResult(1); }

    // users
    Task<User?> IUserRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
    public Task<User?> GetByEmailAsync(string n, CancellationToken ct) => Task.FromResult(Users.FirstOrDefault(u => u.NormalizedEmail == n));
    public Task<bool> EmailExistsAsync(string n, Guid? except, CancellationToken ct) => Task.FromResult(Users.Any(u => u.NormalizedEmail == n && u.Id != except));
    public Task<IReadOnlyList<User>> ListAsync(string? after, int take, string? search, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<User>>(Users.Where(u => after is null || string.CompareOrdinal(u.NormalizedEmail, after) > 0)
            .Where(u => search is null || u.NormalizedEmail.Contains(User.NormalizeEmail(search)))
            .OrderBy(u => u.NormalizedEmail, StringComparer.Ordinal).Take(take).ToList());
    public Task<int> CountInRoleAsync(Guid roleId, CancellationToken ct) => Task.FromResult(Users.Count(u => u.HasRole(roleId)));
    public Task<int> CountActiveInRoleAsync(Guid roleId, CancellationToken ct) => Task.FromResult(Users.Count(u => u.Status == UserStatus.Active && u.HasRole(roleId)));
    public void Add(User user) => Users.Add(user);
    public void Remove(User user) => Users.Remove(user);

    // roles
    Task<Role?> IRoleRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Roles.FirstOrDefault(r => r.Id == id));
    public Task<Role?> GetByNameAsync(string name, CancellationToken ct) => Task.FromResult(Roles.FirstOrDefault(r => r.NormalizedName == Role.Normalize(name)));
    public Task<IReadOnlyList<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) => Task.FromResult<IReadOnlyList<Role>>(Roles.Where(r => ids.Contains(r.Id)).ToList());
    Task<IReadOnlyList<Role>> IRoleRepository.ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Role>>(Roles.OrderBy(r => r.NormalizedName).ToList());
    public Task<bool> NameExistsAsync(string name, Guid? except, CancellationToken ct) => Task.FromResult(Roles.Any(r => r.NormalizedName == Role.Normalize(name) && r.Id != except));
    public Task<int> UserCountAsync(Guid roleId, CancellationToken ct) => CountInRoleAsync(roleId, ct);
    public void Add(Role role) => Roles.Add(role);
    public void Remove(Role role) => Roles.Remove(role);

    // tokens
    public Task<RefreshToken?> GetByHashAsync(byte[] hash, CancellationToken ct) => Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash.SequenceEqual(hash)));
    public Task<RefreshToken?> GetLatestUnusedInSessionAsync(Guid sid, CancellationToken ct) =>
        Task.FromResult(Tokens.Where(t => t.SessionId == sid && t.UsedAt == null && t.RevokedAt == null).OrderByDescending(t => t.CreatedAt).FirstOrDefault());
    public Task RevokeSessionAsync(Guid sid, DateTimeOffset now, CancellationToken ct) { Tokens.Where(t => t.SessionId == sid).ToList().ForEach(t => t.Revoke(now)); return Task.CompletedTask; }
    public Task RevokeAllForUserAsync(Guid uid, DateTimeOffset now, CancellationToken ct) { Tokens.Where(t => t.UserId == uid).ToList().ForEach(t => t.Revoke(now)); return Task.CompletedTask; }
    public Task DeleteAllForUserAsync(Guid uid, CancellationToken ct) { Tokens.RemoveAll(t => t.UserId == uid); return Task.CompletedTask; }
    public void Add(RefreshToken token) => Tokens.Add(token);
}

public sealed class FakeHasher : IPasswordHasher
{
    public string Hash(string password) => "H:" + password;
    public (bool Valid, bool NeedsRehash) Verify(string hash, string password) => (hash == "H:" + password, false);
}

public sealed class FakeTokenService : ITokenService
{
    private static int _n;
    public AccessToken CreateAccessToken(User user, IReadOnlyCollection<string> roleNames, Guid sessionId) =>
        new($"access:{user.Id}:{string.Join(',', roleNames)}", DateTimeOffset.UnixEpoch);
    public (string Token, byte[] Hash) CreateRefreshToken() { var t = "rt" + Interlocked.Increment(ref _n); return (t, HashRefreshToken(t)); }
    public byte[] HashRefreshToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}

public sealed class Fixture
{
    public FakeStore Store { get; } = new();
    public FakeClock Clock { get; } = new();
    public IdentitySettings Settings { get; } = new();
    public Role AdminRole { get; }
    public Role UserRole { get; }

    public Fixture()
    {
        AdminRole = Role.Create("Admin", null, true, Clock.UtcNow);
        UserRole = Role.Create("User", null, true, Clock.UtcNow);
        Store.Roles.AddRange([AdminRole, UserRole]);
    }

    public Unfollowers.Identity.Application.Features.Auth.AuthService Auth() =>
        new(Store, Store, Store, Store, new FakeHasher(), new FakeTokenService(), Clock, Settings);
    public Unfollowers.Identity.Application.Features.Users.UserService Users() =>
        new(Store, Store, Store, Store, new FakeHasher(), Clock, Settings);
    public Unfollowers.Identity.Application.Features.Roles.RoleService RolesSvc() => new(Store, Store, Clock);

    public User AddUser(string email, bool admin = false, string password = "correct-horse-1")
    {
        var u = User.Create(email, null, "H:" + password, Clock.UtcNow);
        u.SetRoles(admin ? [AdminRole.Id, UserRole.Id] : [UserRole.Id], Clock.UtcNow);
        Store.Users.Add(u);
        return u;
    }
}
