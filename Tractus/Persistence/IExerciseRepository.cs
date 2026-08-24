using Tractus.Domain;

namespace Tractus.Persistence;

/* The data-access contract for Exercise. Shared CRUD (GetByIdAsync, GetAllAsync,
 * AddAsync, Update, Delete) comes from IRepository<Exercise> — nothing about it is
 * repeated here. Only what's genuinely specific to Exercise is declared in this file. */
public interface IExerciseRepository : IRepository<Exercise>
{
    // NOTE (phase-14): backs PUT /Exercise/{id}'s existence check — deliberately NOT
    // GetByIdAsync(). See ExerciseRepository.ExistsAsync() for why a tracking lookup
    // there caused a real bug.
    Task<bool> ExistsAsync(Guid id);

    Task UpdateCategoryAsync(Guid exerciseId, string newCategory);

    // A hand-written LINQ query — see the phase-06 README for why there's no
    // alternative to writing this by hand in this ecosystem.
    Task<IReadOnlyList<Exercise>> FindByCategoryAsync(string category);

    // SOLUTION (phase-06 Challenge 3): same pattern as FindByCategoryAsync, filtering on
    // MovementPattern instead.
    Task<IReadOnlyList<Exercise>> FindByMovementPatternAsync(string movementPattern);
}
