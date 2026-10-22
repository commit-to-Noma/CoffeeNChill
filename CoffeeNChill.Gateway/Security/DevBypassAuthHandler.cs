using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace CoffeeNChill.Gateway.Security;

/// <summary>
/// TEMPORARY stand-in until Role 2 adds real JWT authentication.
/// When Auth:DevBypass is true (Development only) every request is treated as logged in, with the role
/// taken from an "X-Dev-Role" header (default Admin) so Admin / Staff / Customer access can be tried in Swagger.
/// When the flag is false it authenticates nobody, so [Authorize] endpoints answer 401. Safe by default.
/// </summary>
public class DevBypassAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "DevBypass";

    private readonly IConfiguration _configuration;

    public DevBypassAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration) : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!_configuration.GetValue<bool>("Auth:DevBypass"))
            return Task.FromResult(AuthenticateResult.NoResult());

        var role = Request.Headers["X-Dev-Role"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role)) role = "Admin";

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, "dev-user"),
            new Claim(ClaimTypes.Role, role)
        }, SchemeName);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
