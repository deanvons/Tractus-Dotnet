using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tractus.Dtos;
using Tractus.Mapping;
using Tractus.Services;

namespace Tractus.Controllers;

/* Presentation layer for User resources — same shape as ExerciseController since
 * phase-08: bind, call the service, map, return. No business logic here; the
 * uniqueness check lives in UserService, not this class.
 *
 * NOTE (phase-12): [Authorize] here, no exceptions — user and profile management need a
 * token for every action, same reasoning as SessionController. */
[ApiController]
[Route("[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService userService;
    private readonly IUserProfileService userProfileService;

    public UserController(IUserService userService, IUserProfileService userProfileService)
    {
        this.userService = userService;
        this.userProfileService = userProfileService;
    }

    /* NOTE (phase-13): idempotent JIT provisioning — safe to call on every app load.
     * First call for a given Keycloak identity creates a User + UserProfile from the
     * token's claims; every later call just resolves and returns them, with no writes.
     * The caller (this action) doesn't know or need to know which path ran — it always
     * gets the same UserWithProfileResponse shape either way.
     *
     * Routed as "me", not "{id}" — ASP.NET Core's routing resolves this correctly
     * against GetById()'s "{id}" template below by literal-segment specificity, the same
     * way Spring's path matching would; no explicit ordering or route constraint needed,
     * verified with curl rather than assumed. */
    /// <summary>Resolves the caller's User and UserProfile from their token, provisioning both on first login.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<UserWithProfileResponse>> GetMe()
    {
        var profile = await userService.FindOrProvisionAsync(User);
        return Ok(profile.ToResponseWithProfile());
    }

    /// <summary>Returns a single user by id, or 404 if no user has that id.</summary>
    /// <param name="id">The user's id.</param>
    [HttpGet("{id}")]
    public async Task<ActionResult<UserResponse>> GetById([FromRoute] Guid id)
    {
        var user = await userService.GetByIdAsync(id);
        return user is null ? NotFound() : Ok(user.ToResponse());
    }

    /// <summary>Registers a new user. Username and email must both be unique.</summary>
    /// <param name="request">The new user's username and email.</param>
    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create([FromBody] UserRequest request)
    {
        var user = request.ToEntity();
        await userService.AddAsync(user);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, user.ToResponse());
    }

    /// <summary>Creates the training profile belonging to an existing user.</summary>
    /// <param name="userId">The owning user's id — the nested route expresses that ownership directly.</param>
    /// <param name="request">The new profile's display name.</param>
    /* POST /User/{userId}/profile — the nested-ownership code goal for this phase. The
     * URL itself says whose profile this is, instead of leaving it to a userId field
     * buried in the request body. Same reasoning as phase-08's
     * POST /Session/{id}/entries. */
    [HttpPost("{userId}/profile")]
    public async Task<ActionResult<UserProfileResponse>> CreateProfile([FromRoute] Guid userId, [FromBody] CreateProfileRequest request)
    {
        var profile = await userProfileService.CreateForUserAsync(userId, request.DisplayName);
        return CreatedAtAction(
            nameof(UserProfileController.GetById), "UserProfile", new { id = profile.Id }, profile.ToResponse());
    }

    /// <summary>Deletes the training profile belonging to a user.</summary>
    /// <param name="userId">The owning user's id.</param>
    /// <returns>204 No Content on success, 404 if the user has no profile.</returns>
    /* SOLUTION (phase-11 Challenge 3): UserProfile -> User is required, configured with
     * the default Cascade delete behavior — unlike TrainingWeek -> Session (SetNull,
     * optional), there is no "unlink but keep the row" option for this pair. Deleting the
     * profile is the only operation that makes sense; there's nothing to unlink it to. */
    [HttpDelete("{userId}/profile")]
    public async Task<IActionResult> DeleteProfile([FromRoute] Guid userId)
    {
        await userProfileService.DeleteByUserIdAsync(userId);
        return NoContent();
    }
}
