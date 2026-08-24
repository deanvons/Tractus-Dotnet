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
 * IExerciseService instead. */
[ApiController]
[Route("[controller]")]
public class ExerciseController : ControllerBase
{
    private readonly IExerciseService exerciseService;

    public ExerciseController(IExerciseService exerciseService)
    {
        this.exerciseService = exerciseService;
    }

    // [FromQuery] binding — both parameters are optional; omitting both returns
    // everything. Only one filter is applied at a time, matching the Java branch's
    // if/else-if chain over the same three query parameters (this port only carries
    // category and movementPattern forward — primaryMuscle was never wired into
    // IExerciseService/IExerciseRepository in this repo's phase-06 scope).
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

    // [FromRoute] binding — [ApiController] infers this from the route template even
    // without the attribute; it's written explicitly here for the code goal it's
    // demonstrating, not because ASP.NET Core requires it.
    [HttpGet("{id}")]
    public async Task<ActionResult<ExerciseResponse>> GetById([FromRoute] Guid id)
    {
        var exercise = await exerciseService.GetByIdAsync(id);
        return exercise is null ? NotFound() : Ok(exercise.ToResponse());
    }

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

    // SOLUTION (phase-08 Challenge 3): PATCH — changes one field on a resource that
    // already fully exists, the same reasoning as SessionController's mark-done action.
    [HttpPatch("{id}/category")]
    public async Task<ActionResult<ExerciseResponse>> Reclassify([FromRoute] Guid id, [FromBody] ReclassifyRequest request)
    {
        await exerciseService.UpdateCategoryAsync(id, request.NewCategory);
        var exercise = await exerciseService.GetByIdAsync(id);
        return Ok(exercise!.ToResponse());
    }
}
