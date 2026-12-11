using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Unfollowers.Api.IntegrationTests;

/// <summary>
/// Runs the real API against a throw-away SQL Server database (created by migrations, dropped on dispose).
/// Server: <c>TEST_SQL_CONNECTION</c> environment variable (CI: SQL Server service container, SQL auth) or, by default,
/// Windows LocalDB. The test login must be able to create/drop databases, i.e. it is privileged, so tests set
/// <c>Security:AllowPrivilegedLogin=true</c>; the startup guard itself is tested with the override off.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin-Passw0rd-123";
    private const string DefaultServer = "Server=(localdb)\\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true";

    private readonly string _db = "UnfollowersTest_" + Guid.NewGuid().ToString("N");
    private readonly bool _allowPrivileged;

    public ApiFactory() : this(true) { }
    internal ApiFactory(bool allowPrivileged) => _allowPrivileged = allowPrivileged;

    private static string Conn(string db)
    {
        var b = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION") ?? DefaultServer) { InitialCatalog = db };
        return b.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Identity"] = Conn(_db),
            ["ConnectionStrings:IdentityMigrations"] = null,
            ["Security:AllowPrivilegedLogin"] = _allowPrivileged ? "true" : "false",
            ["Identity:MigrateOnStartup"] = "true",
            ["Identity:BootstrapAdmin:Email"] = AdminEmail,
            ["Identity:BootstrapAdmin:Password"] = AdminPassword,
            ["RateLimiting:AuthPermitPerMinute"] = "100000",
        }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        try
        {
            SqlConnection.ClearAllPools();
            using var c = new SqlConnection(Conn("master")); c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = $"IF DB_ID('{_db}') IS NOT NULL BEGIN ALTER DATABASE [{_db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_db}]; END";
            cmd.ExecuteNonQuery();
        }
        catch { /* best effort cleanup of a test database */ }
    }
}
