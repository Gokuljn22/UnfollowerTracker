using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Infrastructure.Persistence;
using Unfollowers.Identity.Infrastructure.Security;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<JwtOptions>().Bind(config.GetSection(JwtOptions.Section))
            .Validate(o => o.AccessTokenMinutes is > 0 and <= 60, "Jwt:AccessTokenMinutes must be 1..60");
        services.Configure<BootstrapAdminOptions>(config.GetSection(BootstrapAdminOptions.Section));
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddSingleton(config.GetSection("Identity:Settings").Get<IdentitySettings>() ?? new IdentitySettings());
        services.AddDbContext<IdentityDbContext>(o => o.UseSqlServer(config.GetConnectionString("Identity")
            ?? throw new InvalidOperationException("ConnectionStrings:Identity is not configured."),
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", IdentityDbContext.Schema).EnableRetryOnFailure()));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<IdentityDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddSingleton<Application.Abstractions.IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<JwtKeyProvider>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IdentitySeeder>();
        return services;
    }
}
