using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tractus.Dtos;
using Tractus.Mapping;
using Tractus.Services;

namespace Tractus.Controllers;

/* Presentation layer for UserProfile resources. Both actions here are flat — no owner in
 * the URL — because once a profile exists, looking it up or updating it doesn't need to
 * route through the user that owns it. Only creating one does; see
 * UserController.CreateProfile().
 *
 * NOTE (phase-12): [Authorize] here too — a training profile is exactly the kind of
 * personal data a token requirement exists to protect. */
[ApiController]
[Route("[controller]")]
[Authorize]
public class UserProfileController : ControllerBase
{
    private readonly IUserProfileService userProfileService;

    public UserProfileController(IUserProfileService userProfileService)
    {
        this.userProfileService = userProfileService;
    }

    /// <summary>Returns a single training profile by id, or 404 if no profile has that id.</summary>
    /// <param name="id">The profile's id.</param>
    [HttpGet("{id}")]
    public async Task<ActionResult<UserProfileResponse>> GetById([FromRoute] Guid id)
    {
        var profile = await userProfileService.GetByIdAsync(id);
        return profile is null ? NotFound() : Ok(profile.ToResponse());
    }

    /// <summary>Changes a training profile's display name.</summary>
    /// <param name="id">The profile's id.</param>
    /// <param name="request">The new display name.</param>
    [HttpPatch("{id}/display-name")]
    public async Task<ActionResult<UserProfileResponse>> UpdateDisplayName([FromRoute] Guid id, [FromBody] UpdateDisplayNameRequest request)
    {
        await userProfileService.UpdateDisplayNameAsync(id, request.NewDisplayName);
        var profile = await userProfileService.GetByIdAsync(id);
        return Ok(profile!.ToResponse());
    }
}
