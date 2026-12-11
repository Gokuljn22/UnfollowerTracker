using Unfollowers.Api.Composition;
using Unfollowers.Api.Middleware;
using Unfollowers.Identity.Application.Features;
using Unfollowers.Identity.Application.Features.Auth;
using Unfollowers.Identity.Application.Features.Roles;
using Unfollowers.Identity.Application.Features.Users;
using Unfollowers.SharedKernel;

namespace Unfollowers.Api.Endpoints.Identity;

public static class IdentityEndpoints
{
    public static void MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/v1/auth").WithTags("Auth").RequireRateLimiting(ServiceCollectionExtensions.AuthRateLimit);
        auth.MapPost("/register", async (RegisterRequest r, IAuthService s, CancellationToken ct) =>
            (await s.RegisterAsync(r, ct)).ToHttp(t => Results.Created("/v1/users/me", t))).AllowAnonymous();
        auth.MapPost("/login", async (LoginRequest r, IAuthService s, CancellationToken ct) => (await s.LoginAsync(r, ct)).ToHttp()).AllowAnonymous();
        auth.MapPost("/refresh", async (RefreshRequest r, IAuthService s, CancellationToken ct) => (await s.RefreshAsync(r, ct)).ToHttp()).AllowAnonymous();
        auth.MapPost("/logout", async (LogoutRequest r, IAuthService s, CancellationToken ct) => (await s.LogoutAsync(r, ct)).ToHttp()).AllowAnonymous();
        auth.MapPost("/change-password", async (ChangePasswordRequest r, HttpContext http, IAuthService s, CancellationToken ct) =>
            http.User.GetUserId() is { } id ? (await s.ChangePasswordAsync(id, r, ct)).ToHttp() : Results.Unauthorized());

        app.MapGet("/v1/users/me", async (HttpContext http, IUserService s, CancellationToken ct) =>
            http.User.GetUserId() is { } id ? (await s.GetAsync(id, ct)).ToHttp() : Results.Unauthorized()).WithTags("Users");

        var users = app.MapGroup("/v1/users").WithTags("Users").RequireAuthorization(ServiceCollectionExtensions.AdminPolicy);
        users.MapGet("", async (string? cursor, int? limit, string? search, IUserService s, CancellationToken ct) =>
            (await s.ListAsync(cursor, limit ?? 25, search, ct)).ToHttp());
        users.MapGet("/{id:guid}", async (Guid id, IUserService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp());
        users.MapPost("", async (CreateUserRequest r, IUserService s, CancellationToken ct) =>
            (await s.CreateAsync(r, ct)).ToHttp(u => Results.Created($"/v1/users/{u.Id}", u)));
        users.MapPut("/{id:guid}", async (Guid id, UpdateUserRequest r, HttpContext http, IUserService s, CancellationToken ct) =>
            (await s.UpdateAsync(id, r, http.User.GetUserId() ?? Guid.Empty, ct)).ToHttp());
        users.MapPut("/{id:guid}/roles", async (Guid id, SetUserRolesRequest r, HttpContext http, IUserService s, CancellationToken ct) =>
            (await s.SetRolesAsync(id, r, http.User.GetUserId() ?? Guid.Empty, ct)).ToHttp());
        users.MapDelete("/{id:guid}", async (Guid id, HttpContext http, IUserService s, CancellationToken ct) =>
            (await s.DeleteAsync(id, http.User.GetUserId() ?? Guid.Empty, ct)).ToHttp());

        var roles = app.MapGroup("/v1/roles").WithTags("Roles").RequireAuthorization(ServiceCollectionExtensions.AdminPolicy);
        roles.MapGet("", async (IRoleService s, CancellationToken ct) => (await s.ListAsync(ct)).ToHttp());
        roles.MapGet("/{id:guid}", async (Guid id, IRoleService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp());
        roles.MapPost("", async (CreateRoleRequest r, IRoleService s, CancellationToken ct) =>
            (await s.CreateAsync(r, ct)).ToHttp(x => Results.Created($"/v1/roles/{x.Id}", x)));
        roles.MapPut("/{id:guid}", async (Guid id, UpdateRoleRequest r, IRoleService s, CancellationToken ct) => (await s.UpdateAsync(id, r, ct)).ToHttp());
        roles.MapDelete("/{id:guid}", async (Guid id, IRoleService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp());
    }
}
