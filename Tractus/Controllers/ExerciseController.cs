using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tractus.Domain;
using Tractus.Dtos;
using Tractus.Mapping;
using Tractus.Services;

namespace Tractus.Controllers;

/* Presentation layer for Exercise resources. [ApiController] turns on automatic model
 * validation (an invalid ExerciseRequest never reaches Create()'s body — see the
 * phase-08 README for the contrast with Spring's explicit @Valid) and a few other
 * conveniences (automatic 400 on binding failure, inferred [FromBody]/[FromRoute]).
 *
 * Every action here is short: bind, call the service, map, return. No business logic —
 * if a validation rule or a derivation ends up in this class, it belongs in
 * IExerciseService instead.
 *
 * NOTE (phase-09): the /// comments below are what Swagger UI actually renders for each
 * endpoint — open /swagger and compare. Block comments (the kind used everywhere else in
 * this file and this repo) are invisible to Swashbuckle; only XML doc comments are read.
 *
 * NOTE (phase-12): [Authorize] at the class level protects every action here by default —
 * Create(), DeleteById(), and Reclassify() all need a token. [AllowAnonymous] on GetAll()
 * and GetById() below opts those two back out, matching the Java branch's
 * `requestMatchers(HttpMethod.GET, "/exercises/**").permitAll()`: the exercise catalogue
 * is public read-only data, no training context exposed. This is the one controller in
 * this branch where the class-level default and an action-level override coexist.
 *
 * NOTE (phase-14): Create(), Update(), and DeleteById() now need the Admin realm role
 * specifically, not just any valid token — [Authorize(Roles = "ADMIN")] on each. Role
 * matching is case-sensitive (ClaimsPrincipal.IsInRole() does an ordinal string compare)
 * and this realm's actual role is named "ADMIN" — confirmed via the Keycloak admin API,
 * not the "Admin" title case phase-plan.md's own prose happens to use everywhere it
 * describes this role. Using "Admin" here compiled fine and looked correct on review, but
 * 403'd a real admin-role-holding token in testing — see
 * [What this phase revealed](README.md#-what-this-phase-revealed) for the full story. A
 * caller with a valid, non-admin token gets 403 from these three, not 401 — 401 means "no
 * valid token at all," 403 means "valid token, wrong permissions," and this is genuinely
 * the second case. phase-plan.md names only Create/Update/DeleteById for the ADMIN-only
 * restriction — Reclassify() stayed plain [Authorize] through phase-14, then gained its
 * own, looser role restriction in phase-15 (Challenge 3 below) — see its own comment. */
[ApiController]
[Route("[controller]")]
[Authorize]
public class ExerciseController : ControllerBase
{
    private readonly IExerciseService exerciseService;

    public ExerciseController(IExerciseService exerciseService)
    {
        this.exerciseService = exerciseService;
    }

    /// <summary>
    /// Returns every exercise in the catalogue, optionally filtered by category or
    /// movement pattern. At most one filter is applied — category takes precedence.
    /// </summary>
    /// <param name="category">Optional. Matches <see cref="Exercise.Category"/> exactly.</param>
    /// <param name="movementPattern">Optional. Matches <see cref="Exercise.MovementPattern"/> exactly.</param>
    // [FromQuery] binding — both parameters are optional; omitting both returns
    // everything. Only one filter is applied at a time, matching the Java branch's
    // if/else-if chain over the same three query parameters (this port only carries
    // category and movementPattern forward — primaryMuscle was never wired into
    // IExerciseService/IExerciseRepository in this repo's phase-06 scope).
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExerciseResponse>>> GetAll(
        [FromQuery] string? category, [FromQuery] string? movementPattern)
    {
        IReadOnlyList<Exercise> exercises = category is not null
            ? await exerciseService.FindByCategoryAsync(category)
            : movementPattern is not null
                ? await exerciseService.FindByMovementPatternAsync(movementPattern)
                : await exerciseService.GetAllAsync();

        return Ok(exercises.Select(e => e.ToResponse()));
    }

    /// <summary>Returns a single exercise by id, or 404 if no exercise has that id.</summary>
    /// <param name="id">The exercise's id.</param>
    // [FromRoute] binding — [ApiController] infers this from the route template even
    // without the attribute; it's written explicitly here for the code goal it's
    // demonstrating, not because ASP.NET Core requires it.
    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<ActionResult<ExerciseResponse>> GetById([FromRoute] Guid id)
    {
        var exercise = await exerciseService.GetByIdAsync(id);
        return exercise is null ? NotFound() : Ok(exercise.ToResponse());
    }

    /// <summary>Adds a new exercise to the catalogue. Requires the Admin role.</summary>
    /// <param name="request">The exercise to create. Every field is required.</param>
    /// <returns>201 Created, with the new exercise in the body and its location in the Location header.</returns>
    [Authorize(Roles = "ADMIN")]
    [HttpPost]
    public async Task<ActionResult<ExerciseResponse>> Create([FromBody] ExerciseRequest request)
    {
        var exercise = request.ToEntity();
        await exerciseService.AddAsync(exercise);

        // CreatedAtAction — 201, with a Location header pointing at GetById, and the
        // created resource in the body. Returning the plain object would always be 200;
        // this is exactly the "ActionResult<T> to control status codes explicitly"
        // code goal.
        return CreatedAtAction(nameof(GetById), new { id = exercise.Id }, exercise.ToResponse());
    }

    /// <summary>Replaces every field of an existing exercise. Requires the Admin role.</summary>
    /// <param name="id">The exercise's id.</param>
    /// <param name="request">The exercise's new data. Every field is required, including ones left unchanged.</param>
    /// <returns>200 with the updated exercise, or 404 if no exercise has that id.</returns>
    // NOTE (phase-14): PUT, not PATCH — every field is replaced, not just one. Contrast
    // with Reclassify() below, which changes only Category and stays plain [Authorize].
    [Authorize(Roles = "ADMIN")]
    [HttpPut("{id}")]
    public async Task<ActionResult<ExerciseResponse>> Update([FromRoute] Guid id, [FromBody] ExerciseRequest request)
    {
        // NOTE (phase-14): ExistsAsync(), not GetByIdAsync() — see
        // ExerciseRepository.ExistsAsync()'s comment for the real bug that caused.
        if (!await exerciseService.ExistsAsync(id))
        {
            return NotFound();
        }

        var exercise = request.ToEntity(id);
        exerciseService.Update(exercise);
        return Ok(exercise.ToResponse());
    }

    /// <summary>Deletes an exercise by id. Requires the Admin role.</summary>
    /// <param name="id">The exercise's id.</param>
    /// <returns>204 No Content on success, 404 if no exercise has that id.</returns>
    [Authorize(Roles = "ADMIN")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteById([FromRoute] Guid id)
    {
        var exercise = await exerciseService.GetByIdAsync(id);
        if (exercise is null)
        {
            return NotFound();
        }

        exerciseService.Delete(exercise);
        return NoContent();
    }

    /// <summary>Changes an exercise's category. Every other field is left unchanged. Requires the User or Admin role.</summary>
    /// <param name="id">The exercise's id.</param>
    /// <param name="request">The new category.</param>
    // SOLUTION (phase-08 Challenge 3): PATCH — changes one field on a resource that
    // already fully exists, the same reasoning as SessionController's mark-done action.
    //
    // SOLUTION (phase-14 Challenge 3): was plain [Authorize] (any authenticated caller)
    // through phase-14 — phase-plan.md only named Create/Update/DeleteById for the ADMIN
    // restriction, and this action deliberately stayed out of that set. Restricted here
    // to [Authorize(Roles = "USER,ADMIN")] instead: a comma-separated role list is an OR,
    // not an AND — IsInRole() succeeds if the caller holds either one. Reclassifying an
    // exercise's category is a smaller, more routine action than creating or deleting
    // the catalogue entry outright, so gating it on the plain USER role (not ADMIN-only)
    // fits the action's actual weight better than either leaving it fully open or
    // demanding admin specifically.
    [Authorize(Roles = "USER,ADMIN")]
    [HttpPatch("{id}/category")]
    public async Task<ActionResult<ExerciseResponse>> Reclassify([FromRoute] Guid id, [FromBody] ReclassifyRequest request)
    {
        await exerciseService.UpdateCategoryAsync(id, request.NewCategory);
        var exercise = await exerciseService.GetByIdAsync(id);
        return Ok(exercise!.ToResponse());
    }
}
