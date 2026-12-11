namespace Unfollowers.Identity.Application.Features;

public sealed record RegisterRequest(string Email, string Password, string? DisplayName);
public sealed record LoginRequest(string Email, string Password, string? DeviceId);
public sealed record RefreshRequest(string RefreshToken, string? DeviceId);
public sealed record LogoutRequest(string RefreshToken);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AuthTokens(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken);
public sealed record UserDto(Guid Id, string Email, string? DisplayName, string Status, IReadOnlyList<string> Roles, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record UserPage(IReadOnlyList<UserDto> Items, string? NextCursor);

public sealed record CreateUserRequest(string Email, string Password, string? DisplayName, IReadOnlyList<Guid>? RoleIds);
public sealed record UpdateUserRequest(string Email, string? DisplayName, string Status);
public sealed record SetUserRolesRequest(IReadOnlyList<Guid> RoleIds);

public sealed record RoleDto(Guid Id, string Name, string? Description, bool IsSystem, int UserCount);
public sealed record CreateRoleRequest(string Name, string? Description);
public sealed record UpdateRoleRequest(string Name, string? Description);
