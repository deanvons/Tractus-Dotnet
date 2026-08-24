using Microsoft.AspNetCore.Mvc;
using Tractus.Dtos;
using Tractus.Mapping;
using Tractus.Services;

namespace Tractus.Controllers;

/* Presentation layer for User resources — same shape as ExerciseController since
 * phase-08: bind, call the service, map, return. No business logic here; the
 * uniqueness check lives in UserService, not this class. */
[ApiController]
[Route("[controller]")]
public class UserController : ControllerBase
{
    private readonly IUserService userService;

    public UserController(IUserService userService)
    {
        this.userService = userService;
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
}
