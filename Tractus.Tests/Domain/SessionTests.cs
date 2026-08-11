using Tractus.Domain;

namespace Tractus.Tests.Domain;

public class SessionTests
{
    private static SessionEntry SampleEntry() =>
        new(Guid.NewGuid(),
            new Exercise(Guid.NewGuid(), "Trap Bar Deadlift", "Hinge Power", "Hinge", "Posterior Chain", MovementPredictability.Controlled),
            Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 5, reps: 3, resistance: 100, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0);

    [Fact]
    public void AddEntry_AppendsToEntries()
    {
        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));
        var entry = SampleEntry();

        session.AddEntry(entry);

        Assert.Single(session.Entries);
        Assert.Equal(entry, session.Entries[0]);
    }

    [Fact]
    public void Entries_IsExposedAsReadOnlyList()
    {
        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));
        session.AddEntry(SampleEntry());

        // Entries is IReadOnlyList<SessionEntry> — there is no Add/Remove available on
        // the returned type at all, which is the point: the compiler, not a runtime
        // check, is what prevents external mutation.
        Assert.IsAssignableFrom<IReadOnlyList<SessionEntry>>(session.Entries);
    }
}
