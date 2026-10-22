using Microsoft.AspNetCore.Authentication;

namespace CoffeeNChill.Gateway.Security;

/// <summary>
/// ROLE 2: this is the only place authentication is wired up. Replace the body of
/// AddGatewayAuthentication with AddJwtBearer(...) (keep AddAuthorization) and delete DevBypassAuthHandler.
/// Controllers already carry [AllowAnonymous] / [Authorize(Roles = "Admin,Staff")] and need no changes.
/// Program.cs already calls UseAuthentication() then UseAuthorization().
/// </summary>
public static class AuthSetup
{
    public static IServiceCollection AddGatewayAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(DevBypassAuthHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevBypassAuthHandler>(DevBypassAuthHandler.SchemeName, options => { });

        services.AddAuthorization();
        return services;
    }
}
