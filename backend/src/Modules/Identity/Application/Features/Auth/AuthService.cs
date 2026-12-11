using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.Identity.Domain.Sessions;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Application.Features.Auth;

public interface IAuthService
{
    Task<Result<AuthTokens>> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<Result<AuthTokens>> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<Result<AuthTokens>> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task<Result> LogoutAsync(LogoutRequest request, CancellationToken ct);
    Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct);
}

public sealed class AuthService(
    IUserRepository users, IRoleRepository roles, IRefreshTokenRepository tokens, IUnitOfWork uow,
    IPasswordHasher hasher, ITokenService tokenService, IClock clock, IdentitySettings settings) : IAuthService
{
    private static readonly Error InvalidCredentials = Error.Unauthorized("auth.invalid_credentials", "Email or password is incorrect.");
    private static readonly Error InvalidRefresh = Error.Unauthorized("auth.invalid_refresh_token", "The session is no longer valid. Please sign in again.");

    public async Task<Result<AuthTokens>> RegisterAsync(RegisterRequest r, CancellationToken ct)
    {
        if (Validation.Email(r.Email) is { } e1) return e1;
        if (Validation.Password(r.Password, settings) is { } e2) return e2;
        if (Validation.DisplayName(r.DisplayName) is { } e3) return e3;

        var normalized = User.NormalizeEmail(r.Email);
        if (await users.EmailExistsAsync(normalized, null, ct))
            return Error.Conflict("user.email_taken", "An account with this email already exists.");

        var now = clock.UtcNow;
        var user = User.Create(r.Email, r.DisplayName, hasher.Hash(r.Password), now);
        var userRole = await roles.GetByNameAsync(SystemRoles.User, ct);
        if (userRole is not null) user.SetRoles([userRole.Id], now);
        users.Add(user);

        var issued = IssueSession(user, [userRole?.Name ?? SystemRoles.User], deviceId: null, now);
        await uow.SaveChangesAsync(ct);
        return issued;
    }

    public async Task<Result<AuthTokens>> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Email) || string.IsNullOrEmpty(r.Password)) return InvalidCredentials;
        var now = clock.UtcNow;
        var user = await users.GetByEmailAsync(User.NormalizeEmail(r.Email), ct);
        if (user is null)
        {
            hasher.Verify(DummyHash.Value(hasher), r.Password); // equalise timing
            return InvalidCredentials;
        }
        if (user.IsLockedOut(now))
            return Error.Unauthorized("auth.locked_out", "Too many failed attempts. Try again later.");

        var (valid, rehash) = hasher.Verify(user.PasswordHash, r.Password);
        if (!valid)
        {
            user.RegisterFailedLogin(now, settings.MaxFailedLogins, settings.LockoutDuration);
            await uow.SaveChangesAsync(ct);
            return InvalidCredentials;
        }
        if (user.Status != UserStatus.Active) return Error.Unauthorized("auth.account_disabled", "This account is disabled.");

        user.RegisterSuccessfulLogin();
        if (rehash) user.SetPasswordHash(hasher.Hash(r.Password), now);
        var names = await RoleNamesAsync(user, ct);
        var issued = IssueSession(user, names, r.DeviceId, now);
        await uow.SaveChangesAsync(ct);
        return issued;
    }

    public async Task<Result<AuthTokens>> RefreshAsync(RefreshRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.RefreshToken)) return InvalidRefresh;
        var now = clock.UtcNow;
        var token = await tokens.GetByHashAsync(tokenService.HashRefreshToken(r.RefreshToken), ct);
        if (token is null) return InvalidRefresh;

        if (token.RevokedAt is not null || token.IsExpired(now) || token.SessionExpiresAt <= now) return InvalidRefresh;

        if (token.UsedAt is { } usedAt)
        {
            // Already rotated. Within the replay window and from the same device this is a lost response, not theft.
            var sameDevice = token.DeviceId is not null && string.Equals(token.DeviceId, r.DeviceId, StringComparison.Ordinal);
            if (sameDevice && now - usedAt <= settings.RefreshReplayWindow)
            {
                var orphan = await tokens.GetLatestUnusedInSessionAsync(token.SessionId, ct);
                orphan?.Revoke(now);   // the successor the client never received
            }
            else
            {
                await tokens.RevokeSessionAsync(token.SessionId, now, ct);  // reuse detected: kill the whole family
                await uow.SaveChangesAsync(ct);
                return InvalidRefresh;
            }
        }

        var user = await users.GetByIdAsync(token.UserId, ct);
        if (user is null || user.Status != UserStatus.Active || user.IsLockedOut(now))
        {
            await tokens.RevokeSessionAsync(token.SessionId, now, ct);
            await uow.SaveChangesAsync(ct);
            return InvalidRefresh;
        }

        token.MarkUsed(token.UsedAt ?? now);
        var names = await RoleNamesAsync(user, ct);
        var (raw, hash) = tokenService.CreateRefreshToken();
        tokens.Add(RefreshToken.Issue(token.SessionId, user.Id, hash, token.DeviceId ?? r.DeviceId, now,
            settings.RefreshIdleLifetime, token.SessionExpiresAt));
        var access = tokenService.CreateAccessToken(user, names, token.SessionId);
        await uow.SaveChangesAsync(ct);
        return new AuthTokens(access.Token, access.ExpiresAt, raw);
    }

    public async Task<Result> LogoutAsync(LogoutRequest r, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(r.RefreshToken))
        {
            var token = await tokens.GetByHashAsync(tokenService.HashRefreshToken(r.RefreshToken), ct);
            if (token is not null)
            {
                await tokens.RevokeSessionAsync(token.SessionId, clock.UtcNow, ct);
                await uow.SaveChangesAsync(ct);
            }
        }
        return Result.Success(); // idempotent; never reveals whether the token existed
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordRequest r, CancellationToken ct)
    {
        if (Validation.Password(r.NewPassword, settings) is { } e) return e;
        var user = await users.GetByIdAsync(userId, ct);
        if (user is null) return Error.NotFound("user.not_found", "User not found.");
        if (!hasher.Verify(user.PasswordHash, r.CurrentPassword ?? string.Empty).Valid)
            return Error.Validation("user.current_password_wrong", "Current password is incorrect.");
        var now = clock.UtcNow;
        user.SetPasswordHash(hasher.Hash(r.NewPassword), now);
        await tokens.RevokeAllForUserAsync(userId, now, ct);   // every device must sign in again
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    private AuthTokens IssueSession(User user, IReadOnlyCollection<string> roleNames, string? deviceId, DateTimeOffset now)
    {
        var sessionId = Guid.CreateVersion7();
        var (raw, hash) = tokenService.CreateRefreshToken();
        tokens.Add(RefreshToken.Issue(sessionId, user.Id, hash, deviceId, now, settings.RefreshIdleLifetime, now + settings.RefreshAbsoluteLifetime));
        var access = tokenService.CreateAccessToken(user, roleNames, sessionId);
        return new AuthTokens(access.Token, access.ExpiresAt, raw);
    }

    private async Task<IReadOnlyCollection<string>> RoleNamesAsync(User user, CancellationToken ct)
    {
        var found = await roles.GetByIdsAsync(user.Roles.Select(r => r.RoleId).ToList(), ct);
        return found.Select(r => r.Name).ToList();
    }

    private static class DummyHash
    {
        private static string? _hash;
        public static string Value(IPasswordHasher h) => _hash ??= h.Hash("not-a-real-password-for-timing-only");
    }
}
