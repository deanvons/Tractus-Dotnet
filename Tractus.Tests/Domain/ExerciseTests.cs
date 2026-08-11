using Tractus.Domain;

namespace Tractus.Tests.Domain;

public class ExerciseTests
{
    [Fact]
    public void Constructor_SetsAllProperties()
    {
        var id = Guid.NewGuid();

        var exercise = new Exercise(id, "Trap Bar Deadlift", "Hinge Power", "Hinge", "Posterior Chain", MovementPredictability.Controlled);

        Assert.Equal(id, exercise.Id);
        Assert.Equal("Trap Bar Deadlift", exercise.Name);
        Assert.Equal("Hinge Power", exercise.Category);
        Assert.Equal("Hinge", exercise.MovementPattern);
        Assert.Equal("Posterior Chain", exercise.PrimaryMuscle);
        Assert.Equal(MovementPredictability.Controlled, exercise.MovementPredictability);
    }

    [Fact]
    public void ToString_IncludesNameAndCategory()
    {
        var exercise = new Exercise(Guid.NewGuid(), "Suitcase Carry", "Anti-Rotation / SI", "Carry", "Obliques", MovementPredictability.Dynamic);

        var text = exercise.ToString();

        Assert.Contains("Suitcase Carry", text);
        Assert.Contains("Anti-Rotation / SI", text);
    }
}
