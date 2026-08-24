using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Tractus.Controllers;

/* Teaching endpoint, not a domain resource — exists solely to give you a clean target for
 * demonstrating that a valid JWT grants access. No service, no repository, no inspection
 * of the token's claims; phase-13 replaces this with real owner-scoped endpoints that
 * read claims off the token. Bare "token-check" route, no [Route("[controller]")] prefix
 * — a deliberate one-off matching the Java repo's /token-check exactly, not a second
 * casing convention for this repo's routes. */
[ApiController]
[Authorize]
public class AccessController : ControllerBase
{
    /// <summary>
    /// Returns 200 if a valid JWT is present in the Authorization header. No user lookup,
    /// no claim extraction — reaching this method at all proves the authentication
    /// middleware accepted the token.
    /// </summary>
    [HttpGet("token-check")]
    public IActionResult AccessCheck() => Ok(new { message = "Token accepted. Your training data is accessible." });

    /* SOLUTION (phase-12 Challenge 3, stretch): app.UseAuthentication() (Program.cs)
     * populates HttpContext.User with a ClaimsPrincipal built from the token's claims
     * before this action ever runs — Claims is just the raw list already sitting there.
     * Nothing here extracts anything specific yet; that's phase-13's job. This previews
     * the exact object phase-13's claim-extraction code reads from.
     *
     * NOTE: ToDictionary() throws if the same claim type appears twice — checked against
     * a real Keycloak-issued token, and this realm's claim set has no duplicates (each
     * type, including "realm_access" and "resource_access", appears exactly once). Worth
     * knowing as a real limitation of this diagnostic endpoint, not something this repo
     * happened to dodge by luck. */
    /// <summary>Returns every claim on the current request's token, as a flat dictionary.</summary>
    [HttpGet("token-claims")]
    public IActionResult TokenClaims() =>
        Ok(User.Claims.ToDictionary(claim => claim.Type, claim => claim.Value));
}
