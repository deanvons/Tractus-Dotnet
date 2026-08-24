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
     * NOTE (phase-14): this used to be a flat ToDictionary(claim => claim.Type, claim =>
     * claim.Value) — correct back in phase-12, when this realm's claim set genuinely had
     * no duplicate types. Program.cs's OnTokenValidated handler (added this phase) adds
     * one ClaimTypes.Role claim per Keycloak realm role, and a caller with more than one
     * role now has several claims sharing that same type — ToDictionary() threw "An item
     * with the same key has already been added" the first time this ran against a real
     * multi-role token. Grouped by type instead, with every value for a type collected
     * into an array, so a caller with N roles gets an N-element array back instead of a
     * crash. */
    /// <summary>Returns every claim on the current request's token, grouped by claim type.</summary>
    [HttpGet("token-claims")]
    public IActionResult TokenClaims() =>
        Ok(User.Claims.GroupBy(claim => claim.Type).ToDictionary(g => g.Key, g => g.Select(c => c.Value).ToArray()));
}
