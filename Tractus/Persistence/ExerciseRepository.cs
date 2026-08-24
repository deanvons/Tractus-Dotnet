using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

/* Compare this to EfExerciseRepository from phase-05 — GetByIdAsync, GetAllAsync, and
 * AddAsync are gone entirely, inherited from EfRepository<Exercise> unchanged. All
 * that's left here is what's genuinely specific to Exercise. */
public class ExerciseRepository : EfRepository<Exercise>, IExerciseRepository
{
    public ExerciseRepository(TractusDbContext context) : base(context)
    {
    }

    /* NOTE (phase-14): a genuine bug, caught while building PUT /Exercise/{id}, not a
     * hypothetical. The controller's existence check first called GetByIdAsync() (via
     * FindAsync(), which tracks whatever it returns), then discarded that instance and
     * built a brand-new Exercise with the same id to pass to Update(). EF Core's change
     * tracker already had a DIFFERENT tracked instance for that same key from the first
     * call, and Update() tried to attach a second one — "The instance of entity type
     * 'Exercise' cannot be tracked because another instance with the same key value...
     * is already being tracked." AnyAsync() never materializes or tracks an entity at
     * all, so the existence check and the later Update() no longer collide. */
    public async Task<bool> ExistsAsync(Guid id) => await Context.Exercises.AnyAsync(e => e.Id == id);

    public async Task UpdateCategoryAsync(Guid exerciseId, string newCategory)
    {
        /* Load the tracked entity via the inherited GetByIdAsync(), call the one
         * sanctioned mutation method, then save via the inherited Update(). This is the
         * pattern EF Core expects: SaveChanges() looks at what changed on tracked
         * entities since they were loaded, not at a SQL statement you wrote yourself.
         * Reclassify() exists on Exercise precisely so this call is possible — see the
         * phase-05 README for why Category couldn't stay readonly. */
        var exercise = await GetByIdAsync(exerciseId);
        if (exercise is null)
        {
            throw new InvalidOperationException($"No exercise found with id {exerciseId}.");
        }

        exercise.Reclassify(newCategory);
        Update(exercise);
    }

    /* A hand-written LINQ Where clause — this is the method the phase-06 README's
     * entire divergence discussion is about. There is no framework feature in this
     * ecosystem that could generate this from a method name; this is what "the
     * implementation doesn't disappear for custom queries" looks like in code. */
    public async Task<IReadOnlyList<Exercise>> FindByCategoryAsync(string category) =>
        await Context.Exercises.Where(e => e.Category == category).ToListAsync();

    // SOLUTION (phase-06 Challenge 3).
    public async Task<IReadOnlyList<Exercise>> FindByMovementPatternAsync(string movementPattern) =>
        await Context.Exercises.Where(e => e.MovementPattern == movementPattern).ToListAsync();
}
