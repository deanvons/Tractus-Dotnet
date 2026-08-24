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
}
