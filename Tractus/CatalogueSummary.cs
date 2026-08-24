using Tractus.Services;

namespace Tractus;

// SOLUTION (phase-04 Challenge 3): takes IExerciseService via constructor injection,
// exactly the same pattern DomainWiringDemo uses. The container doesn't care that this
// class exists for a challenge solution rather than "real" functionality — any class
// with a constructor asking for a registered interface gets resolved the same way.
//
// NOTE (phase-07): this used to depend on IExerciseRepository directly. Once the service
// layer exists, this class counts as presentation too — it's resolved in Program.cs and
// prints straight to the console, the same role DomainWiringDemo plays — so it moved
// onto IExerciseService for the same reason DomainWiringDemo did.
public class CatalogueSummary : ICatalogueSummary
{
    private readonly IExerciseService exerciseService;

    public CatalogueSummary(IExerciseService exerciseService)
    {
        this.exerciseService = exerciseService;
    }

    public async Task<string> DescribeAsync()
    {
        var catalogue = await exerciseService.GetAllAsync();
        var categoryCount = catalogue.Select(e => e.Category).Distinct().Count();

        return $"{catalogue.Count} exercises across {categoryCount} categories";
    }
}
