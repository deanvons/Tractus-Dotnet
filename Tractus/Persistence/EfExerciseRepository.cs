using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

/* Compare this to AdoExerciseRepository from phase-03/04 — same interface, same method
 * signatures, radically shorter bodies. Every method here is a few lines of LINQ against
 * context.Exercises; no SQL text, no DbDataReader, no manual mapping anywhere. */
public class EfExerciseRepository : IExerciseRepository
{
    private readonly TractusDbContext context;

    public EfExerciseRepository(TractusDbContext context)
    {
        this.context = context;
    }

    public IReadOnlyList<Exercise> GetAll() => context.Exercises.ToList();

    public void Insert(Exercise exercise)
    {
        context.Exercises.Add(exercise);
        context.SaveChanges();
    }

    public void UpdateCategory(Guid exerciseId, string newCategory)
    {
        /* Load the tracked entity, call the one sanctioned mutation method, then save.
         * This is the pattern EF Core expects: SaveChanges() looks at what changed on
         * tracked entities since they were loaded (or Added), not at a SQL statement you
         * wrote yourself. Reclassify() exists on Exercise precisely so this call is
         * possible — see the phase-05 README for why Category couldn't stay readonly. */
        var exercise = context.Exercises.Single(e => e.Id == exerciseId);
        exercise.Reclassify(newCategory);
        context.SaveChanges();
    }

    public void DeleteById(Guid exerciseId)
    {
        var exercise = context.Exercises.Single(e => e.Id == exerciseId);
        context.Exercises.Remove(exercise);
        context.SaveChanges();
    }

    // SOLUTION (phase-05 Challenge 3): a LINQ Where clause instead of a hand-written
    // parameterized SQL WHERE — EF Core translates this into SQL itself.
    public IReadOnlyList<Exercise> FindByCategory(string category) =>
        context.Exercises.Where(e => e.Category == category).ToList();
}
