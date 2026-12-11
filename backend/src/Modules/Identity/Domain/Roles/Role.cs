namespace Unfollowers.Identity.Domain.Roles;

public sealed class Role
{
    public const int NameMaxLength = 64;
    public const int DescriptionMaxLength = 256;

    private Role() { }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public string NormalizedName { get; private set; } = default!;
    public string? Description { get; private set; }
    /// <summary>System roles (Admin, User) cannot be renamed or deleted.</summary>
    public bool IsSystem { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    public static Role Create(string name, string? description, bool isSystem, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = name.Trim(),
        NormalizedName = Normalize(name),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsSystem = isSystem,
        CreatedAt = now,
    };

    public void Update(string name, string? description)
    {
        Name = name.Trim();
        NormalizedName = Normalize(name);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}

public static class SystemRoles
{
    public const string Admin = "Admin";
    public const string User = "User";
}
