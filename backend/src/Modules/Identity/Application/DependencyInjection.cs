using Microsoft.Extensions.DependencyInjection;
using Unfollowers.Identity.Application.Features.Auth;
using Unfollowers.Identity.Application.Features.Roles;
using Unfollowers.Identity.Application.Features.Users;

namespace Unfollowers.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        return services;
    }
}
