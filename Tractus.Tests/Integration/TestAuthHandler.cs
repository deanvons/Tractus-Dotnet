using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Tractus.Tests.Integration;

/* The direct .NET analog of Spring Security Test's @WithMockUser — authenticates every
 * request against this test host as a fake, but genuinely authenticated, caller, with no
 * real Keycloak token involved at all. Every request handled by this scheme succeeds
 * [Authorize]'s base "is there a valid identity" check; none of them carry a
 * ClaimTypes.Role claim, so every request fails an [Authorize(Roles = "ADMIN")] check
 * specifically — exactly the "authenticated, not authorized" shape
 * ExerciseAuthorizationTests needs.
 *
 * Swapped in via ConfigureTestServices() as the default scheme, replacing the real
 * JwtBearer scheme Program.cs registers — the test never touches Keycloak, never needs a
 * real token, and still exercises the actual [Authorize(Roles=...)] middleware, which is
 * the one thing a Moq-based controller test structurally cannot do. */
public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "TestScheme";

    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        Claim[] claims =
        [
            new(ClaimTypes.Name, "test-non-admin-caller"),
            new("sub", "test-sub-non-admin"),
            // Deliberately no ClaimTypes.Role claim of any kind — this identity is
            // authenticated but holds no role at all, not even a non-admin one.
        ];

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
