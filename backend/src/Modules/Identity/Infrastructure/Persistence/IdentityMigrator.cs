using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Unfollowers.Identity.Infrastructure.Persistence;

/// <summary>
/// Applies EF migrations with the dedicated MIGRATION login (ConnectionStrings:IdentityMigrations), never with the runtime login.
/// Production applies an idempotent SQL script in a deployment step instead of calling this.
/// </summary>
public static class IdentityMigrator
{
    public const string MigrationsConnectionName = "IdentityMigrations";

    public static string ResolveConnectionString(IConfiguration config, out bool usedSeparateLogin)
    {
        var migrations = config.GetConnectionString(MigrationsConnectionName);
        usedSeparateLogin = !string.IsNullOrWhiteSpace(migrations);
        return usedSeparateLogin ? migrations! : config.GetConnectionString("Identity")
            ?? throw new InvalidOperationException("ConnectionStrings:Identity is not configured.");
    }

    public static async Task MigrateAsync(IConfiguration config, ILogger logger, CancellationToken ct = default)
    {
        var cs = ResolveConnectionString(config, out var separate);
        if (!separate) logger.LogWarning("ConnectionStrings:{Name} is not set: migrations run with the runtime connection. Configure the separate migration login.", MigrationsConnectionName);
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer(cs, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", IdentityDbContext.Schema))
            .Options;
        await using var db = new IdentityDbContext(options);
        await db.Database.MigrateAsync(ct);
    }
}
