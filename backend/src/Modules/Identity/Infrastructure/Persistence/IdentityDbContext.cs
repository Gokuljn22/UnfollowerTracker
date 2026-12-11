using Microsoft.EntityFrameworkCore;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.Identity.Domain.Sessions;

namespace Unfollowers.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "identity";

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);

        b.Entity<Role>(e =>
        {
            e.ToTable("Role");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(Role.NameMaxLength).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(Role.NameMaxLength).IsRequired();
            e.Property(x => x.Description).HasMaxLength(Role.DescriptionMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.NormalizedName).IsUnique();   // integrity constraint (unique name), not a performance index
        });

        b.Entity<User>(e =>
        {
            e.ToTable("User");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Email).HasMaxLength(User.EmailMaxLength).IsRequired();
            e.Property(x => x.NormalizedEmail).HasMaxLength(User.EmailMaxLength).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(User.DisplayNameMaxLength);
            e.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
            e.Property(x => x.Status).HasConversion<byte>();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.NormalizedEmail).IsUnique();  // integrity + serves keyset paging order
            e.ToTable(t => t.HasCheckConstraint("CK_User_Status", "[Status] IN (1,2)"));
            e.HasMany(x => x.Roles).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        b.Entity<UserRole>(e =>
        {
            e.ToTable("UserRole");
            e.HasKey(x => new { x.UserId, x.RoleId });
            e.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.ToTable("RefreshToken");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.TokenHash).HasMaxLength(32).IsFixedLength().IsRequired();
            e.Property(x => x.DeviceId).HasMaxLength(128);
            e.HasIndex(x => x.TokenHash).IsUnique();        // lookup by hash is the only access path; uniqueness required
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken ct) => await base.SaveChangesAsync(ct);
}
