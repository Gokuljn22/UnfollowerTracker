using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Unfollowers.Api.Composition;
using Unfollowers.Api.Endpoints.Identity;
using Unfollowers.Api.Middleware;
using Unfollowers.Identity.Application;
using Unfollowers.Identity.Infrastructure;
using Unfollowers.Identity.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddApiRateLimiting(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<IdentityDbContext>("identity-db");

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) { app.UseHsts(); }
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment()) app.MapOpenApi().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapIdentityEndpoints();

// Startup order: 1) migrate with the MIGRATION login (Development only; production applies an idempotent script in a
// deployment step), 2) refuse a privileged RUNTIME database login before anything is seeded or served, 3) seed.
if (app.Configuration.GetValue("Identity:MigrateOnStartup", false))
{
    await IdentityMigrator.MigrateAsync(app.Configuration, app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations"));
}
await using (var startupScope = app.Services.CreateAsyncScope())
{
    var logger = startupScope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    await DatabaseSecurityGuard.EnsureLeastPrivilegeAsync(
        startupScope.ServiceProvider.GetRequiredService<IdentityDbContext>(),
        app.Configuration.GetValue("Security:AllowPrivilegedLogin", false), logger);
}
if (app.Configuration.GetValue("Identity:SeedOnStartup", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>()
        .SeedAsync(scope.ServiceProvider.GetRequiredService<IOptions<BootstrapAdminOptions>>().Value);
}

app.Run();

public partial class Program;
