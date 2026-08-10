using Tractus.Persistence;

namespace Tractus;

// SOLUTION (Challenge 3): takes IExerciseRepository via constructor injection, exactly
// the same pattern DomainWiringDemo uses. The container doesn't care that this class
// exists for a challenge solution rather than "real" functionality — any class with a
// constructor asking for a registered interface gets resolved the same way.
public class CatalogueSummary : ICatalogueSummary
{
    private readonly IExerciseRepository exerciseRepository;

    public CatalogueSummary(IExerciseRepository exerciseRepository)
    {
        this.exerciseRepository = exerciseRepository;
    }

    public async Task<string> DescribeAsync()
    {
        var catalogue = await exerciseRepository.GetAllAsync();
        var categoryCount = catalogue.Select(e => e.Category).Distinct().Count();

        return $"{catalogue.Count} exercises across {categoryCount} categories";
    }
}
