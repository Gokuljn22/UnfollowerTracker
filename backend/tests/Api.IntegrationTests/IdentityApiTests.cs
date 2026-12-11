using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Unfollowers.Api.IntegrationTests;

public sealed class IdentityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private sealed record Tokens(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken);
    private static string NewEmail() => $"u{Guid.NewGuid():N}@test.local";
    private const string Pw = "Sup3r-Secret-Pass";

    private HttpClient Anon() => factory.CreateClient();
    private static HttpClient With(HttpClient c, string token) { c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); return c; }

    private async Task<Tokens> Login(string email, string password, string? device = null)
    {
        var r = await Anon().PostAsJsonAsync("/v1/auth/login", new { email, password, deviceId = device });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<Tokens>())!;
    }
    private async Task<HttpClient> AdminClient() => With(Anon(), (await Login(ApiFactory.AdminEmail, ApiFactory.AdminPassword)).AccessToken);
    private async Task<(HttpClient Client, string Email, Tokens T)> NewUser()
    {
        var email = NewEmail();
        var r = await Anon().PostAsJsonAsync("/v1/auth/register", new { email, password = Pw, displayName = "T" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var t = (await r.Content.ReadFromJsonAsync<Tokens>())!;
        return (With(Anon(), t.AccessToken), email, t);
    }
    private static async Task<string?> Code(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("code", out var c) ? c.GetString() : null;

    [Fact]
    public async Task Protected_endpoints_reject_anonymous_but_health_is_open()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anon().GetAsync("/v1/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anon().GetAsync("/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anon().GetAsync("/v1/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Anon().GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Register_login_me_flow_returns_user_with_User_role_and_no_secrets()
    {
        var (c, email, _) = await NewUser();
        var me = await c.GetAsync("/v1/users/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadAsStringAsync();
        Assert.Contains(email, body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"User\"", body);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", body, StringComparison.OrdinalIgnoreCase);
        await Login(email, Pw);
    }

    [Fact]
    public async Task Register_validation_and_duplicates_use_problem_details_with_codes()
    {
        var bad = await Anon().PostAsJsonAsync("/v1/auth/register", new { email = "nope", password = Pw });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
        Assert.Equal("user.email_invalid", await Code(bad));
        Assert.Equal("application/problem+json", bad.Content.Headers.ContentType?.MediaType);
        var (_, email, _) = await NewUser();
        var dup = await Anon().PostAsJsonAsync("/v1/auth/register", new { email = email.ToUpperInvariant(), password = Pw });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        Assert.Equal("user.email_taken", await Code(dup));
        var malformed = await Anon().PostAsync("/v1/auth/login", new StringContent("{not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_gives_generic_401()
    {
        var (_, email, _) = await NewUser();
        var r = await Anon().PostAsJsonAsync("/v1/auth/login", new { email, password = "wrong-password-1" });
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal("auth.invalid_credentials", await Code(r));
    }

    [Fact]
    public async Task Refresh_rotates_and_reuse_of_old_token_after_window_kills_the_session()
    {
        var (_, email, _) = await NewUser();
        var t1 = await Login(email, Pw, "dev1");
        var r2 = await Anon().PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = t1.RefreshToken, deviceId = "dev1" });
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        var t2 = (await r2.Content.ReadFromJsonAsync<Tokens>())!;
        Assert.NotEqual(t1.RefreshToken, t2.RefreshToken);
        // other device presenting the already-used token = theft -> family revoked, including the legitimate successor
        var theft = await Anon().PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = t1.RefreshToken, deviceId = "attacker" });
        Assert.Equal(HttpStatusCode.Unauthorized, theft.StatusCode);
        var after = await Anon().PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = t2.RefreshToken, deviceId = "dev1" });
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        var (_, email, _) = await NewUser();
        var t = await Login(email, Pw);
        Assert.Equal(HttpStatusCode.NoContent, (await Anon().PostAsJsonAsync("/v1/auth/logout", new { refreshToken = t.RefreshToken })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anon().PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = t.RefreshToken })).StatusCode);
    }

    [Fact]
    public async Task Tampered_and_unsigned_tokens_are_rejected()
    {
        var (_, _, t) = await NewUser();
        var parts = t.AccessToken.Split('.');
        var tampered = $"{parts[0]}.{Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"sub\":\"x\",\"role\":\"Admin\"}")).TrimEnd('=').Replace('+', '-').Replace('/', '_')}.{parts[2]}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await With(Anon(), tampered).GetAsync("/v1/users/me")).StatusCode);
        string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var none = $"{B64("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{parts[1]}.";
        Assert.Equal(HttpStatusCode.Unauthorized, (await With(Anon(), none).GetAsync("/v1/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await With(Anon(), "garbage").GetAsync("/v1/users/me")).StatusCode);
    }

    [Fact]
    public async Task Normal_user_gets_403_on_admin_endpoints_and_admin_gets_200()
    {
        var (user, _, _) = await NewUser();
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/v1/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsJsonAsync("/v1/roles", new { name = "X" })).StatusCode);
        var admin = await AdminClient();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/v1/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/v1/roles")).StatusCode);
    }

    [Fact]
    public async Task Role_crud_end_to_end_with_system_role_protection()
    {
        var admin = await AdminClient();
        var created = await admin.PostAsJsonAsync("/v1/roles", new { name = "Moderator " + Guid.NewGuid().ToString("N")[..6], description = "d" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var role = (await created.Content.ReadFromJsonAsync<JsonElement>());
        var id = role.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/v1/roles/{id}")).StatusCode);
        var upd = await admin.PutAsJsonAsync($"/v1/roles/{id}", new { name = "Renamed " + Guid.NewGuid().ToString("N")[..6], description = "d2" });
        Assert.Equal(HttpStatusCode.OK, upd.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/v1/roles/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/v1/roles/{id}")).StatusCode);

        var list = await admin.GetFromJsonAsync<JsonElement>("/v1/roles");
        var adminRole = list.EnumerateArray().First(r => r.GetProperty("name").GetString() == "Admin").GetProperty("id").GetGuid();
        var del = await admin.DeleteAsync($"/v1/roles/{adminRole}");
        Assert.Equal(HttpStatusCode.Conflict, del.StatusCode);
        Assert.Equal("role.system_immutable", await Code(del));
        var dup = await admin.PostAsJsonAsync("/v1/roles", new { name = "admin" });
        Assert.Equal("role.name_taken", await Code(dup));
    }

    [Fact]
    public async Task User_crud_end_to_end_including_role_assignment_effect_on_tokens()
    {
        var admin = await AdminClient();
        var email = NewEmail();
        var roles = await admin.GetFromJsonAsync<JsonElement>("/v1/roles");
        var adminRoleId = roles.EnumerateArray().First(r => r.GetProperty("name").GetString() == "Admin").GetProperty("id").GetGuid();

        var created = await admin.PostAsJsonAsync("/v1/users", new { email, password = Pw, displayName = "Created" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var upd = await admin.PutAsJsonAsync($"/v1/users/{id}", new { email, displayName = "Renamed", status = "Active" });
        Assert.Equal(HttpStatusCode.OK, upd.StatusCode);
        Assert.Contains("Renamed", await upd.Content.ReadAsStringAsync());

        // new user is not an admin until granted
        var before = With(Anon(), (await Login(email, Pw)).AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await before.GetAsync("/v1/users")).StatusCode);
        var setRoles = await admin.PutAsJsonAsync($"/v1/users/{id}/roles", new { roleIds = new[] { adminRoleId } });
        Assert.Equal(HttpStatusCode.OK, setRoles.StatusCode);
        var after = With(Anon(), (await Login(email, Pw)).AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await after.GetAsync("/v1/users")).StatusCode);

        // disable => cannot log in; delete => gone
        await admin.PutAsJsonAsync($"/v1/users/{id}/roles", new { roleIds = Array.Empty<Guid>() });
        await admin.PutAsJsonAsync($"/v1/users/{id}", new { email, displayName = "Renamed", status = "Disabled" });
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anon().PostAsJsonAsync("/v1/auth/login", new { email, password = Pw })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/v1/users/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/v1/users/{id}")).StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_delete_self_and_list_paging_walks_all_users()
    {
        var admin = await AdminClient();
        var me = await admin.GetFromJsonAsync<JsonElement>("/v1/users/me");
        var del = await admin.DeleteAsync($"/v1/users/{me.GetProperty("id").GetGuid()}");
        Assert.Equal(HttpStatusCode.Conflict, del.StatusCode);
        for (var i = 0; i < 5; i++) await NewUser();
        var seen = new HashSet<string>(); string? cursor = null; var pages = 0;
        do
        {
            var page = await admin.GetFromJsonAsync<JsonElement>($"/v1/users?limit=2{(cursor is null ? "" : "&cursor=" + Uri.EscapeDataString(cursor))}");
            foreach (var u in page.GetProperty("items").EnumerateArray()) Assert.True(seen.Add(u.GetProperty("email").GetString()!));
            cursor = page.GetProperty("nextCursor").ValueKind == JsonValueKind.Null ? null : page.GetProperty("nextCursor").GetString();
            pages++;
        } while (cursor is not null && pages < 100);
        Assert.True(seen.Count >= 6);
        Assert.True(pages >= 3);
    }

    [Fact]
    public async Task Change_password_ends_other_sessions()
    {
        var (c, email, t) = await NewUser();
        var change = await c.PostAsJsonAsync("/v1/auth/change-password", new { currentPassword = Pw, newPassword = "An0ther-Strong-Pass" });
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anon().PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = t.RefreshToken })).StatusCode);
        await Login(email, "An0ther-Strong-Pass");
    }

    [Fact]
    public async Task Password_is_stored_hashed_in_database()
    {
        var (_, email, _) = await NewUser();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Unfollowers.Identity.Infrastructure.Persistence.IdentityDbContext>();
        var u = db.Users.Single(x => x.NormalizedEmail == email.ToUpperInvariant());
        Assert.DoesNotContain(Pw, u.PasswordHash);
        Assert.StartsWith("AQAAAA", u.PasswordHash);   // ASP.NET Core Identity v3 PBKDF2 format marker
    }
}

public sealed class RateLimitTests
{
    [Fact]
    public async Task Auth_endpoints_return_429_after_the_configured_limit()
    {
        await using var root = new ApiFactory();
        await using var factory = root.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
            c.AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:AuthPermitPerMinute"] = "3" })));
        var client = factory.CreateClient();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
            codes.Add((await client.PostAsJsonAsync("/v1/auth/login", new { email = "x@y.com", password = "nope-nope-nope" })).StatusCode);
        Assert.Equal(3, codes.Count(c => c == HttpStatusCode.Unauthorized));
        Assert.Equal(3, codes.Count(c => c == HttpStatusCode.TooManyRequests));
    }
}
