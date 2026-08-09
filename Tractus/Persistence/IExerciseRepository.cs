using Tractus.Domain;

namespace Tractus.Persistence;

/* The data-access contract for Exercise. Notice what's absent: no DbConnection, no
 * DbCommand, no SQL, anywhere in this file. A caller depending on this interface knows
 * what operations exist and nothing about how they're carried out. */
public interface IExerciseRepository
{
    IReadOnlyList<Exercise> GetAll();
    void Insert(Exercise exercise);
    void UpdateCategory(Guid exerciseId, string newCategory);

    // SOLUTION (Challenge 3): remove a single exercise from the catalogue by id.
    void DeleteById(Guid exerciseId);

    // SOLUTION (phase-05 Challenge 3): retrieve every exercise in a given category.
    IReadOnlyList<Exercise> FindByCategory(string category);
}
