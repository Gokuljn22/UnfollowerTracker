using Unfollowers.Identity.Application.Features;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.SharedKernel;
using Xunit;

namespace Unfollowers.Identity.UnitTests;

public class AuthServiceTests
{
    private const string Pw = "correct-horse-1";

    [Fact]
    public async Task Register_creates_user_with_User_role_and_normalised_email()
    {
        var f = new Fixture();
        var r = await f.Auth().RegisterAsync(new("  Jane@Example.com ", Pw, "Jane"), default);
        Assert.True(r.IsSuccess);
        var u = Assert.Single(f.Store.Users);
        Assert.Equal("JANE@EXAMPLE.COM", u.NormalizedEmail);
        Assert.True(u.HasRole(f.UserRole.Id));
        Assert.False(u.HasRole(f.AdminRole.Id));
    }

    [Theory]
    [InlineData("", Pw, "user.email_required")]
    [InlineData("not-an-email", Pw, "user.email_invalid")]
    [InlineData("a@b.com", "short", "user.password_too_short")]
    public async Task Register_rejects_invalid_input(string email, string pw, string code)
    {
        var r = await new Fixture().Auth().RegisterAsync(new(email, pw, null), default);
        Assert.Equal(code, r.Error!.Code);
        Assert.Equal(ErrorType.Validation, r.Error.Type);
    }

    [Fact]
    public async Task Register_duplicate_email_is_conflict_case_insensitive()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var r = await f.Auth().RegisterAsync(new("A@B.COM", Pw, null), default);
        Assert.Equal("user.email_taken", r.Error!.Code);
    }

    [Fact]
    public async Task Login_wrong_password_and_unknown_user_return_the_same_error()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var wrong = await f.Auth().LoginAsync(new("a@b.com", "nope-nope-nope", null), default);
        var unknown = await f.Auth().LoginAsync(new("x@b.com", "nope-nope-nope", null), default);
        Assert.Equal(wrong.Error, unknown.Error);
        Assert.Equal(ErrorType.Unauthorized, wrong.Error!.Type);
    }

    [Fact]
    public async Task Login_locks_account_after_max_failures_even_for_correct_password()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        for (var i = 0; i < f.Settings.MaxFailedLogins; i++) await f.Auth().LoginAsync(new("a@b.com", "bad-password-1", null), default);
        var locked = await f.Auth().LoginAsync(new("a@b.com", Pw, null), default);
        Assert.Equal("auth.locked_out", locked.Error!.Code);
        f.Clock.Advance(f.Settings.LockoutDuration + TimeSpan.FromSeconds(1));
        Assert.True((await f.Auth().LoginAsync(new("a@b.com", Pw, null), default)).IsSuccess);
    }

    [Fact]
    public async Task Disabled_user_cannot_login()
    {
        var f = new Fixture(); var u = f.AddUser("a@b.com"); u.SetStatus(UserStatus.Disabled, f.Clock.UtcNow);
        Assert.Equal("auth.account_disabled", (await f.Auth().LoginAsync(new("a@b.com", Pw, null), default)).Error!.Code);
    }

    [Fact]
    public async Task Refresh_rotates_token_and_old_token_is_marked_used()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var login = (await f.Auth().LoginAsync(new("a@b.com", Pw, "dev1"), default)).Value;
        var next = await f.Auth().RefreshAsync(new(login.RefreshToken, "dev1"), default);
        Assert.True(next.IsSuccess);
        Assert.NotEqual(login.RefreshToken, next.Value.RefreshToken);
        Assert.Equal(1, f.Store.Tokens.Count(t => t.UsedAt != null));
    }

    [Fact]
    public async Task Refresh_reuse_after_replay_window_revokes_whole_session()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var login = (await f.Auth().LoginAsync(new("a@b.com", Pw, "dev1"), default)).Value;
        var next = (await f.Auth().RefreshAsync(new(login.RefreshToken, "dev1"), default)).Value;
        f.Clock.Advance(f.Settings.RefreshReplayWindow + TimeSpan.FromSeconds(1));
        Assert.True((await f.Auth().RefreshAsync(new(login.RefreshToken, "dev1"), default)).IsFailure);   // stolen/replayed old token
        Assert.True((await f.Auth().RefreshAsync(new(next.RefreshToken, "dev1"), default)).IsFailure);    // legitimate successor now dead too
        Assert.All(f.Store.Tokens, t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task Refresh_replay_inside_window_from_same_device_succeeds_and_kills_the_lost_successor()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var login = (await f.Auth().LoginAsync(new("a@b.com", Pw, "dev1"), default)).Value;
        var lost = (await f.Auth().RefreshAsync(new(login.RefreshToken, "dev1"), default)).Value;   // response never reaches client
        f.Clock.Advance(TimeSpan.FromSeconds(5));
        var retry = await f.Auth().RefreshAsync(new(login.RefreshToken, "dev1"), default);
        Assert.True(retry.IsSuccess);
        Assert.True((await f.Auth().RefreshAsync(new(lost.RefreshToken, "dev1"), default)).IsFailure);   // orphaned successor was revoked
        Assert.Contains(f.Store.Tokens, t => t.RevokedAt != null);   // the orphaned successor was revoked
    }

    [Fact]
    public async Task Refresh_replay_inside_window_from_other_device_is_treated_as_theft()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var login = (await f.Auth().LoginAsync(new("a@b.com", Pw, "dev1"), default)).Value;
        await f.Auth().RefreshAsync(new(login.RefreshToken, "dev1"), default);
        Assert.True((await f.Auth().RefreshAsync(new(login.RefreshToken, "attacker"), default)).IsFailure);
        Assert.All(f.Store.Tokens, t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task Refresh_fails_after_idle_expiry_and_after_logout()
    {
        var f = new Fixture(); f.AddUser("a@b.com");
        var a = (await f.Auth().LoginAsync(new("a@b.com", Pw, null), default)).Value;
        await f.Auth().LogoutAsync(new(a.RefreshToken), default);
        Assert.True((await f.Auth().RefreshAsync(new(a.RefreshToken, null), default)).IsFailure);
        var b = (await f.Auth().LoginAsync(new("a@b.com", Pw, null), default)).Value;
        f.Clock.Advance(f.Settings.RefreshIdleLifetime + TimeSpan.FromDays(1));
        Assert.True((await f.Auth().RefreshAsync(new(b.RefreshToken, null), default)).IsFailure);
    }

    [Fact]
    public async Task Change_password_revokes_all_sessions_and_requires_current_password()
    {
        var f = new Fixture(); var u = f.AddUser("a@b.com");
        var t = (await f.Auth().LoginAsync(new("a@b.com", Pw, null), default)).Value;
        Assert.Equal("user.current_password_wrong", (await f.Auth().ChangePasswordAsync(u.Id, new("wrong", "brand-new-pass-1"), default)).Error!.Code);
        Assert.True((await f.Auth().ChangePasswordAsync(u.Id, new(Pw, "brand-new-pass-1"), default)).IsSuccess);
        Assert.True((await f.Auth().RefreshAsync(new(t.RefreshToken, null), default)).IsFailure);
        Assert.True((await f.Auth().LoginAsync(new("a@b.com", "brand-new-pass-1", null), default)).IsSuccess);
    }
}

public class UserServiceTests
{
    [Fact]
    public async Task Cannot_delete_or_disable_or_demote_the_last_active_admin()
    {
        var f = new Fixture(); var admin = f.AddUser("admin@x.com", admin: true); var other = f.AddUser("o@x.com");
        var svc = f.Users();
        Assert.Equal("user.last_admin", (await svc.DeleteAsync(admin.Id, other.Id, default)).Error!.Code);
        Assert.Equal("user.last_admin", (await svc.UpdateAsync(admin.Id, new("admin@x.com", null, "Disabled"), other.Id, default)).Error!.Code);
        Assert.Equal("user.last_admin", (await svc.SetRolesAsync(admin.Id, new([f.UserRole.Id]), other.Id, default)).Error!.Code);
    }

    [Fact]
    public async Task Admin_cannot_delete_disable_or_demote_self_even_with_other_admins()
    {
        var f = new Fixture(); var a = f.AddUser("a@x.com", admin: true); f.AddUser("b@x.com", admin: true);
        var svc = f.Users();
        Assert.Equal("user.cannot_delete_self", (await svc.DeleteAsync(a.Id, a.Id, default)).Error!.Code);
        Assert.Equal("user.cannot_disable_self", (await svc.UpdateAsync(a.Id, new("a@x.com", null, "Disabled"), a.Id, default)).Error!.Code);
        Assert.Equal("user.cannot_demote_self", (await svc.SetRolesAsync(a.Id, new([f.UserRole.Id]), a.Id, default)).Error!.Code);
    }

    [Fact]
    public async Task Disabling_a_user_revokes_their_sessions_and_delete_removes_tokens()
    {
        var f = new Fixture(); var admin = f.AddUser("a@x.com", admin: true); var u = f.AddUser("u@x.com");
        await f.Auth().LoginAsync(new("u@x.com", "correct-horse-1", null), default);
        await f.Users().UpdateAsync(u.Id, new("u@x.com", null, "Disabled"), admin.Id, default);
        Assert.All(f.Store.Tokens.Where(t => t.UserId == u.Id), t => Assert.NotNull(t.RevokedAt));
        Assert.True((await f.Users().DeleteAsync(u.Id, admin.Id, default)).IsSuccess);
        Assert.DoesNotContain(f.Store.Tokens, t => t.UserId == u.Id);
        Assert.DoesNotContain(f.Store.Users, x => x.Id == u.Id);
    }

    [Fact]
    public async Task Create_defaults_to_User_role_and_rejects_unknown_roles()
    {
        var f = new Fixture();
        var ok = await f.Users().CreateAsync(new("n@x.com", "correct-horse-1", "N", null), default);
        Assert.Equal(["User"], ok.Value.Roles);
        var bad = await f.Users().CreateAsync(new("m@x.com", "correct-horse-1", null, [Guid.NewGuid()]), default);
        Assert.Equal("role.unknown", bad.Error!.Code);
    }

    [Fact]
    public async Task List_uses_keyset_paging_without_gaps_or_duplicates()
    {
        var f = new Fixture(); foreach (var i in Enumerable.Range(0, 7)) f.AddUser($"user{i}@x.com");
        var seen = new List<string>(); string? cursor = null;
        do { var page = (await f.Users().ListAsync(cursor, 3, null, default)).Value; seen.AddRange(page.Items.Select(x => x.Email)); cursor = page.NextCursor; } while (cursor is not null);
        Assert.Equal(7, seen.Count); Assert.Equal(7, seen.Distinct().Count());
        Assert.Equal(seen.OrderBy(s => s.ToUpperInvariant(), StringComparer.Ordinal), seen);
        Assert.Equal("page.cursor_invalid", (await f.Users().ListAsync("!!!", 3, null, default)).Error!.Code);
    }

    [Fact]
    public async Task Update_email_conflict_is_reported()
    {
        var f = new Fixture(); var admin = f.AddUser("a@x.com", admin: true); f.AddUser("taken@x.com"); var u = f.AddUser("u@x.com");
        Assert.Equal("user.email_taken", (await f.Users().UpdateAsync(u.Id, new("TAKEN@x.com", null, "Active"), admin.Id, default)).Error!.Code);
    }
}

public class RoleServiceTests
{
    [Fact]
    public async Task Create_update_delete_custom_role()
    {
        var f = new Fixture(); var svc = f.RolesSvc();
        var created = (await svc.CreateAsync(new("Support Agent", "helps users"), default)).Value;
        Assert.False(created.IsSystem);
        Assert.Equal("role.name_taken", (await svc.CreateAsync(new("support agent", null), default)).Error!.Code);
        Assert.Equal("Support Lead", (await svc.UpdateAsync(created.Id, new("Support Lead", null), default)).Value.Name);
        Assert.True((await svc.DeleteAsync(created.Id, default)).IsSuccess);
        Assert.Equal("role.not_found", (await svc.GetAsync(created.Id, default)).Error!.Code);
    }

    [Fact]
    public async Task System_roles_cannot_be_renamed_or_deleted_and_roles_in_use_cannot_be_deleted()
    {
        var f = new Fixture(); var svc = f.RolesSvc();
        Assert.Equal("role.system_immutable", (await svc.DeleteAsync(f.AdminRole.Id, default)).Error!.Code);
        Assert.Equal("role.system_immutable", (await svc.UpdateAsync(f.UserRole.Id, new("Member", null), default)).Error!.Code);
        Assert.True((await svc.UpdateAsync(f.UserRole.Id, new("USER", "new description"), default)).IsSuccess);   // description edit allowed
        var custom = (await svc.CreateAsync(new("Beta", null), default)).Value;
        var u = f.AddUser("u@x.com"); u.SetRoles([custom.Id], f.Clock.UtcNow);
        Assert.Equal("role.in_use", (await svc.DeleteAsync(custom.Id, default)).Error!.Code);
    }

    [Theory]
    [InlineData("", "role.name_required")]
    [InlineData("bad<script>", "role.name_invalid")]
    public async Task Role_name_validation(string name, string code) =>
        Assert.Equal(code, (await new Fixture().RolesSvc().CreateAsync(new(name, null), default)).Error!.Code);
}
