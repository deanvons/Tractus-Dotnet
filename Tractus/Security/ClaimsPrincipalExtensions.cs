using System.Security.Claims;

namespace Tractus.Security;

/* The one place in this codebase that reads the "sub" claim name directly. If Keycloak's
 * claim structure ever changes, this is the single spot to update — SessionController and
 * UserController both call GetSub() instead of reading HttpContext.User themselves, and
 * everything past that point works with a plain string or a resolved domain User, never
 * touching ClaimsPrincipal again. (UserService.FindOrProvisionAsync also reads
 * "preferred_username"/"email" directly off the ClaimsPrincipal it's handed — that's a
 * single call site with no second caller, so it didn't earn its own extension method the
 * way "sub" did.) */
public static class ClaimsPrincipalExtensions
{
    /* sub is Keycloak's stable, opaque identifier for a user — it never changes even if
     * their email or preferred_username is edited later in Keycloak's admin console. */
    public static string GetSub(this ClaimsPrincipal principal) =>
        principal.FindFirst("sub")?.Value
        ?? throw new InvalidOperationException("Token has no sub claim.");
}
