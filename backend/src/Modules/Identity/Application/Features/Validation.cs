using System.Net.Mail;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Application.Features;

internal static class Validation
{
    public static Error? Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return Error.Validation("user.email_required", "Email is required.");
        var e = email.Trim();
        if (e.Length > User.EmailMaxLength || !MailAddress.TryCreate(e, out var m) || m.Address != e || !e.Contains('.', StringComparison.Ordinal) && !e.Contains('@', StringComparison.Ordinal))
            return Error.Validation("user.email_invalid", "Email address is not valid.");
        return null;
    }

    public static Error? Password(string? password, IdentitySettings s)
    {
        if (string.IsNullOrEmpty(password) || password.Length < s.MinPasswordLength)
            return Error.Validation("user.password_too_short", $"Password must be at least {s.MinPasswordLength} characters.");
        if (password.Length > 128) return Error.Validation("user.password_too_long", "Password must be at most 128 characters.");
        return null;
    }

    public static Error? DisplayName(string? name) =>
        name is { Length: > User.DisplayNameMaxLength } ? Error.Validation("user.display_name_too_long", $"Display name must be at most {User.DisplayNameMaxLength} characters.") : null;

    public static Error? RoleName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return Error.Validation("role.name_required", "Role name is required.");
        var n = name.Trim();
        if (n.Length > Role.NameMaxLength) return Error.Validation("role.name_too_long", $"Role name must be at most {Role.NameMaxLength} characters.");
        if (!n.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
            return Error.Validation("role.name_invalid", "Role name may contain letters, digits, spaces, '-' and '_' only.");
        return null;
    }

    public static Error? RoleDescription(string? d) =>
        d is { Length: > Role.DescriptionMaxLength } ? Error.Validation("role.description_too_long", $"Description must be at most {Role.DescriptionMaxLength} characters.") : null;
}

internal static class Mapping
{
    public static UserDto ToDto(User u, IReadOnlyDictionary<Guid, string> roleNames) => new(
        u.Id, u.Email, u.DisplayName, u.Status.ToString(),
        u.Roles.Select(r => roleNames.TryGetValue(r.RoleId, out var n) ? n : r.RoleId.ToString()).OrderBy(n => n, StringComparer.Ordinal).ToList(),
        u.CreatedAt, u.UpdatedAt);
}
