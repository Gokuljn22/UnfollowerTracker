using System.Text;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Application.Features.Users;

public interface IUserService
{
    Task<Result<UserDto>> GetAsync(Guid id, CancellationToken ct);
    Task<Result<UserPage>> ListAsync(string? cursor, int limit, string? search, CancellationToken ct);
    Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<Result<UserDto>> UpdateAsync(Guid id, UpdateUserRequest request, Guid actorId, CancellationToken ct);
    Task<Result<UserDto>> SetRolesAsync(Guid id, SetUserRolesRequest request, Guid actorId, CancellationToken ct);
    Task<Result> DeleteAsync(Guid id, Guid actorId, CancellationToken ct);
}

public sealed class UserService(
    IUserRepository users, IRoleRepository roles, IRefreshTokenRepository tokens, IUnitOfWork uow,
    IPasswordHasher hasher, IClock clock, IdentitySettings settings) : IUserService
{
    public const int MaxPageSize = 100;

    public async Task<Result<UserDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct);
        return user is null ? NotFound : await ToDtoAsync(user, ct);
    }

    public async Task<Result<UserPage>> ListAsync(string? cursor, int limit, string? search, CancellationToken ct)
    {
        limit = Math.Clamp(limit <= 0 ? 25 : limit, 1, MaxPageSize);
        string? after = null;
        if (!string.IsNullOrEmpty(cursor))
        {
            try { after = Encoding.UTF8.GetString(Convert.FromBase64String(cursor.Replace('-', '+').Replace('_', '/').PadRight((cursor.Length + 3) / 4 * 4, '='))); }
            catch (FormatException) { return Error.Validation("page.cursor_invalid", "The cursor is not valid."); }
        }
        var rows = await users.ListAsync(after, limit + 1, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), ct);
        var page = rows.Take(limit).ToList();
        var names = await RoleNamesAsync(page, ct);
        string? next = rows.Count > limit
            ? Convert.ToBase64String(Encoding.UTF8.GetBytes(page[^1].NormalizedEmail)).TrimEnd('=').Replace('+', '-').Replace('/', '_')
            : null;
        return new UserPage(page.Select(u => Mapping.ToDto(u, names)).ToList(), next);
    }

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequest r, CancellationToken ct)
    {
        if (Validation.Email(r.Email) is { } e1) return e1;
        if (Validation.Password(r.Password, settings) is { } e2) return e2;
        if (Validation.DisplayName(r.DisplayName) is { } e3) return e3;
        if (await users.EmailExistsAsync(User.NormalizeEmail(r.Email), null, ct))
            return Error.Conflict("user.email_taken", "An account with this email already exists.");

        var now = clock.UtcNow;
        var user = User.Create(r.Email, r.DisplayName, hasher.Hash(r.Password), now);
        var roleIds = r.RoleIds?.Distinct().ToList();
        if (roleIds is null or { Count: 0 })
        {
            var def = await roles.GetByNameAsync(SystemRoles.User, ct);
            roleIds = def is null ? [] : [def.Id];
        }
        else if ((await roles.GetByIdsAsync(roleIds, ct)).Count != roleIds.Count)
            return Error.Validation("role.unknown", "One or more roles do not exist.");
        user.SetRoles(roleIds, now);
        users.Add(user);
        await uow.SaveChangesAsync(ct);
        return await ToDtoAsync(user, ct);
    }

    public async Task<Result<UserDto>> UpdateAsync(Guid id, UpdateUserRequest r, Guid actorId, CancellationToken ct)
    {
        if (Validation.Email(r.Email) is { } e1) return e1;
        if (Validation.DisplayName(r.DisplayName) is { } e2) return e2;
        if (!Enum.TryParse<UserStatus>(r.Status, true, out var status) || !Enum.IsDefined(status))
            return Error.Validation("user.status_invalid", "Status must be Active or Disabled.");
        var user = await users.GetByIdAsync(id, ct);
        if (user is null) return NotFound;
        if (await users.EmailExistsAsync(User.NormalizeEmail(r.Email), id, ct))
            return Error.Conflict("user.email_taken", "An account with this email already exists.");

        var now = clock.UtcNow;
        if (status == UserStatus.Disabled && user.Status == UserStatus.Active)
        {
            if (id == actorId) return Error.Conflict("user.cannot_disable_self", "You cannot disable your own account.");
            if (await IsLastActiveAdminAsync(user, ct)) return LastAdmin;
            await tokens.RevokeAllForUserAsync(id, now, ct);   // disabling ends all sessions
        }
        user.UpdateProfile(r.Email, r.DisplayName, now);
        user.SetStatus(status, now);
        await uow.SaveChangesAsync(ct);
        return await ToDtoAsync(user, ct);
    }

    public async Task<Result<UserDto>> SetRolesAsync(Guid id, SetUserRolesRequest r, Guid actorId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct);
        if (user is null) return NotFound;
        var ids = (r.RoleIds ?? []).Distinct().ToList();
        var found = await roles.GetByIdsAsync(ids, ct);
        if (found.Count != ids.Count) return Error.Validation("role.unknown", "One or more roles do not exist.");

        var admin = await roles.GetByNameAsync(SystemRoles.Admin, ct);
        if (admin is not null && user.HasRole(admin.Id) && !ids.Contains(admin.Id))
        {
            if (id == actorId) return Error.Conflict("user.cannot_demote_self", "You cannot remove your own Admin role.");
            if (await IsLastActiveAdminAsync(user, ct)) return LastAdmin;
        }
        user.SetRoles(ids, clock.UtcNow);
        await uow.SaveChangesAsync(ct);
        return await ToDtoAsync(user, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, Guid actorId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct);
        if (user is null) return NotFound;
        if (id == actorId) return Error.Conflict("user.cannot_delete_self", "You cannot delete your own account here.");
        if (await IsLastActiveAdminAsync(user, ct)) return LastAdmin;
        await tokens.DeleteAllForUserAsync(id, ct);   // real deletion, no soft delete (ADR-0003)
        users.Remove(user);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static readonly Error NotFound = Error.NotFound("user.not_found", "User not found.");
    private static readonly Error LastAdmin = Error.Conflict("user.last_admin", "At least one active Admin must remain.");

    private async Task<bool> IsLastActiveAdminAsync(User user, CancellationToken ct)
    {
        var admin = await roles.GetByNameAsync(SystemRoles.Admin, ct);
        if (admin is null || !user.HasRole(admin.Id) || user.Status != UserStatus.Active) return false;
        return await users.CountActiveInRoleAsync(admin.Id, ct) <= 1;
    }

    private async Task<UserDto> ToDtoAsync(User user, CancellationToken ct) =>
        Mapping.ToDto(user, await RoleNamesAsync([user], ct));

    private async Task<IReadOnlyDictionary<Guid, string>> RoleNamesAsync(IEnumerable<User> list, CancellationToken ct)
    {
        var ids = list.SelectMany(u => u.Roles.Select(r => r.RoleId)).Distinct().ToList();
        return (await roles.GetByIdsAsync(ids, ct)).ToDictionary(r => r.Id, r => r.Name);
    }
}
