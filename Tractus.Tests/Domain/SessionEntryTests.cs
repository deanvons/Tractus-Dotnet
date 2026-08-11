using Tractus.Domain;

namespace Tractus.Tests.Domain;

public class SessionEntryTests
{
    private static Exercise SampleExercise() =>
        new(Guid.NewGuid(), "Half Kneel Press", "Vertical Push", "Press", "Shoulders", MovementPredictability.Controlled);

    [Fact]
    public void Constructor_SetsReadonlyAndMutableFields()
    {
        var exercise = SampleExercise();
        var entry = new SessionEntry(
            Guid.NewGuid(), exercise, Mode.SetRepPerSide, Laterality.Left,
            done: false, sets: 3, reps: 8, resistance: 20, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0);

        Assert.Equal(exercise, entry.Exercise);
        Assert.Equal(Mode.SetRepPerSide, entry.Mode);
        Assert.Equal(Laterality.Left, entry.Laterality);
        Assert.False(entry.Done);
        Assert.Equal(3, entry.Sets);
        Assert.Equal(8, entry.Reps);
    }

    [Fact]
    public void Done_CanBeMarkedCompleteAfterConstruction()
    {
        var entry = new SessionEntry(
            Guid.NewGuid(), SampleExercise(), Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 5, reps: 3, resistance: 100, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0);

        entry.Done = true;
        entry.Sets = 6;

        Assert.True(entry.Done);
        Assert.Equal(6, entry.Sets);
    }
}
