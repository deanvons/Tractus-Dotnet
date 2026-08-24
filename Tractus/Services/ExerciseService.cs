using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus.Services;

/* Sits between DomainWiringDemo and IExerciseRepository. Most methods here are one-line
 * pass-throughs — that's expected, not a sign this layer is pointless. The blank-input
 * checks below are the part a repository has no business knowing about, and the
 * presentation layer shouldn't have to repeat everywhere it calls these methods. */
public class ExerciseService : IExerciseService
{
    private readonly IExerciseRepository exerciseRepository;

    public ExerciseService(IExerciseRepository exerciseRepository)
    {
        this.exerciseRepository = exerciseRepository;
    }

    public Task<IReadOnlyList<Exercise>> GetAllAsync() => exerciseRepository.GetAllAsync();

    public Task<Exercise?> GetByIdAsync(Guid id) => exerciseRepository.GetByIdAsync(id);

    public Task AddAsync(Exercise exercise) => exerciseRepository.AddAsync(exercise);

    public void Update(Exercise exercise) => exerciseRepository.Update(exercise);

    public Task<bool> ExistsAsync(Guid id) => exerciseRepository.ExistsAsync(id);

    public Task UpdateCategoryAsync(Guid exerciseId, string newCategory) =>
        exerciseRepository.UpdateCategoryAsync(exerciseId, newCategory);

    public Task<IReadOnlyList<Exercise>> FindByCategoryAsync(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            throw new ArgumentException("Category must not be blank.", nameof(category));
        }

        return exerciseRepository.FindByCategoryAsync(category);
    }

    public Task<IReadOnlyList<Exercise>> FindByMovementPatternAsync(string movementPattern)
    {
        if (string.IsNullOrWhiteSpace(movementPattern))
        {
            throw new ArgumentException("Movement pattern must not be blank.", nameof(movementPattern));
        }

        return exerciseRepository.FindByMovementPatternAsync(movementPattern);
    }

    public void Delete(Exercise exercise) => exerciseRepository.Delete(exercise);
}
