using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Unfollowers.Identity.Infrastructure.Persistence;
using Xunit;

namespace Unfollowers.Api.IntegrationTests;

public class DatabaseSecurityTests
{
    private static DatabasePrivilegeReport Report(bool sys = false, bool owner = false, bool ddl = false, bool control = false) => new(sys, owner, ddl, control, "test-login");

    [Fact] public void Least_privilege_login_is_accepted() => DatabaseSecurityGuard.Evaluate(Report(), false, NullLogger.Instance);

    [Theory]
    [InlineData(true, false, false, false, "sysadmin")]
    [InlineData(false, true, false, false, "db_owner")]
    [InlineData(false, false, true, false, "db_ddladmin")]
    [InlineData(false, false, false, true, "CONTROL SERVER")]
    public void Privileged_login_is_refused_with_clear_message(bool sys, bool owner, bool ddl, bool control, string expected)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => DatabaseSecurityGuard.Evaluate(Report(sys, owner, ddl, control), false, NullLogger.Instance));
        Assert.Contains(expected, ex.Message);
        Assert.Contains("Refusing to start", ex.Message);
        Assert.DoesNotContain("Password", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact] public void Explicit_test_override_allows_privileged_login() => DatabaseSecurityGuard.Evaluate(Report(sys: true), true, NullLogger.Instance);

    [Fact]
    public void Host_refuses_to_start_with_a_sysadmin_login_when_override_is_off()
    {
        // The default test server login (LocalDB owner / CI container 'sa') is sysadmin, so the real startup guard must trip.
        using var factory = new ApiFactory(allowPrivileged: false);
        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        var all = string.Join(" | ", Flatten(ex).Select(e => e.Message));
        Assert.Contains("Refusing to start", all);
    }

    [Fact]
    public async Task Host_reports_the_login_privileges_it_runs_with_in_tests_only_when_overridden()
    {
        using var factory = new ApiFactory(allowPrivileged: true);
        using var scope = factory.Services.CreateScope();
        var report = await DatabaseSecurityGuard.ReadAsync(scope.ServiceProvider.GetRequiredService<IdentityDbContext>(), default);
        Assert.True(report.IsPrivileged);   // proves the guard really reads privileges and the override is what let the test host start
    }

    [Fact]
    public void Migrations_use_the_separate_login_when_configured_and_fall_back_with_a_warning_otherwise()
    {
        var both = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:Identity"] = "Server=a;User Id=app", ["ConnectionStrings:IdentityMigrations"] = "Server=a;User Id=migrator" }).Build();
        Assert.Equal("Server=a;User Id=migrator", IdentityMigrator.ResolveConnectionString(both, out var separate));
        Assert.True(separate);
        var onlyApp = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Identity"] = "Server=a;User Id=app" }).Build();
        Assert.Equal("Server=a;User Id=app", IdentityMigrator.ResolveConnectionString(onlyApp, out separate));
        Assert.False(separate);
        Assert.Throws<InvalidOperationException>(() => IdentityMigrator.ResolveConnectionString(new ConfigurationBuilder().Build(), out _));
    }

    private static IEnumerable<Exception> Flatten(Exception e) { for (var x = e; x is not null; x = x.InnerException) yield return x; }
}
