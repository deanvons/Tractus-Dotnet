using Tractus.Domain;

namespace Tractus.Services;

// The business-logic contract for Exercise operations. Notice the shape mirrors
// IExerciseRepository closely — most of this layer really is pass-through, and that's
// fine; see the phase-07 README for why a thin layer still earns its place.
public interface IExerciseService
{
    Task<IReadOnlyList<Exercise>> GetAllAsync();

    // NOTE (phase-08): added for ExerciseController's GET /{id} and DELETE /{id}
    // actions — a thin pass-through to the repository, same as most of this interface.
    Task<Exercise?> GetByIdAsync(Guid id);

    Task AddAsync(Exercise exercise);

    // NOTE (phase-14): backs the new PUT /Exercise/{id} — a full replace, unlike
    // UpdateCategoryAsync's single-field change below. Sync, matching Delete() — both
    // wrap IRepository<T>.Update()/Delete(), which are sync themselves. See
    // EfRepository<T> for why.
    void Update(Exercise exercise);

    // NOTE (phase-14): the existence check PUT /Exercise/{id} actually uses — see
    // ExerciseRepository.ExistsAsync() for why GetByIdAsync() isn't safe to reuse here.
    Task<bool> ExistsAsync(Guid id);

    Task UpdateCategoryAsync(Guid exerciseId, string newCategory);
    Task<IReadOnlyList<Exercise>> FindByCategoryAsync(string category);
    Task<IReadOnlyList<Exercise>> FindByMovementPatternAsync(string movementPattern);
    void Delete(Exercise exercise);
}
