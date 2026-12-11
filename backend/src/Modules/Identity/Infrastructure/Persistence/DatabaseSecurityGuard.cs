using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Unfollowers.Identity.Infrastructure.Persistence;

/// <summary>Privileges the runtime database principal holds, as reported by SQL Server.</summary>
public sealed record DatabasePrivilegeReport(bool IsSysAdmin, bool IsDbOwner, bool IsDdlAdmin, bool HasControlServer, string LoginName)
{
    public bool IsPrivileged => IsSysAdmin || IsDbOwner || IsDdlAdmin || HasControlServer;

    public string Describe() => string.Join(", ", new[]
    {
        IsSysAdmin ? "sysadmin" : null, IsDbOwner ? "db_owner" : null,
        IsDdlAdmin ? "db_ddladmin" : null, HasControlServer ? "CONTROL SERVER" : null,
    }.Where(x => x is not null));
}

/// <summary>
/// Startup guard: the API must run with a least-privilege login (no sysadmin, no db_owner/db_ddladmin, no CONTROL SERVER).
/// Schema changes belong to the separate migration login. Fails closed with a clear message.
/// </summary>
public static class DatabaseSecurityGuard
{
    public static async Task EnsureLeastPrivilegeAsync(IdentityDbContext db, bool allowPrivilegedForTestsOnly, ILogger logger, CancellationToken ct = default)
    {
        var report = await ReadAsync(db, ct);
        Evaluate(report, allowPrivilegedForTestsOnly, logger);
    }

    /// <summary>Pure decision logic (unit-testable). Throws when privileged and not explicitly overridden.</summary>
    public static void Evaluate(DatabasePrivilegeReport report, bool allowPrivilegedForTestsOnly, ILogger logger)
    {
        if (!report.IsPrivileged) { logger.LogInformation("Database login '{Login}' verified as least-privilege.", report.LoginName); return; }
        if (allowPrivilegedForTestsOnly)
        {
            logger.LogWarning("SECURITY OVERRIDE ACTIVE: database login '{Login}' is privileged ({Privileges}) and Security:AllowPrivilegedLogin=true. This must never be set outside automated tests.", report.LoginName, report.Describe());
            return;
        }
        throw new InvalidOperationException(
            $"Refusing to start: the application's database login '{report.LoginName}' is privileged ({report.Describe()}). " +
            "Use the least-privilege application login (unfollowers_app); schema changes use the separate migration login. See deploy/environments/dev/sql/00-README.md.");
    }

    public static async Task<DatabasePrivilegeReport> ReadAsync(IdentityDbContext db, CancellationToken ct)
    {
        var conn = db.Database.GetDbConnection();
        var wasClosed = conn.State != System.Data.ConnectionState.Open;
        if (wasClosed) await conn.OpenAsync(ct);
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT CAST(IS_SRVROLEMEMBER('sysadmin') AS int),
                       CAST(IS_MEMBER('db_owner') AS int),
                       CAST(IS_MEMBER('db_ddladmin') AS int),
                       CAST(ISNULL(HAS_PERMS_BY_NAME(NULL, NULL, 'CONTROL SERVER'), 0) AS int),
                       SUSER_SNAME()
                """;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            static bool Flag(System.Data.Common.DbDataReader r, int i) => !r.IsDBNull(i) && r.GetInt32(i) == 1;
            return new DatabasePrivilegeReport(Flag(r, 0), Flag(r, 1), Flag(r, 2), Flag(r, 3), r.IsDBNull(4) ? "unknown" : r.GetString(4));
        }
        finally { if (wasClosed) await conn.CloseAsync(); }
    }
}
