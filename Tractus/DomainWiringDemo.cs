using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus;

/* Everything phase-01/phase-02's DemoDomainWiring() did, minus every line of SQL. This
 * class's constructor is the "manual dependency injection" code goal made literal: it
 * takes IExerciseRepository and ISessionRepository as parameters and never constructs
 * either itself, never opens a connection, never knows ADO.NET exists. */
public class DomainWiringDemo
{
    private readonly IExerciseRepository exerciseRepository;
    private readonly ISessionRepository sessionRepository;

    public DomainWiringDemo(IExerciseRepository exerciseRepository, ISessionRepository sessionRepository)
    {
        this.exerciseRepository = exerciseRepository;
        this.sessionRepository = sessionRepository;
    }

    public void Run()
    {
        var seedCatalogue = new List<Exercise>
        {
            new(Guid.NewGuid(), "Half Kneel Press", "Vertical Push", "Press", "Shoulders"),
            new(Guid.NewGuid(), "Trap Bar Deadlift", "Hinge Power", "Hinge", "Posterior Chain"),
            new(Guid.NewGuid(), "Suitcase Carry", "Anti-Rotation / SI", "Carry", "Obliques"),
            new(Guid.NewGuid(), "Chest Supported Row", "Horizontal Pull", "Pull", "Upper Back"),
            new(Guid.NewGuid(), "Pallof Press", "Anti-Rotation / SI", "Anti-Rotation", "Core"),
            new(Guid.NewGuid(), "Goblet Squat", "Bilateral Lower Body", "Squat", "Quadriceps"),
            /* SOLUTION (Challenge 3): a seventh catalogue entry, seeded and then
             * deleted below, deliberately never wired into a SessionEntry so removing
             * it doesn't disturb the catalogue[n] indices the session-building code
             * further down still relies on. */
            new(Guid.NewGuid(), "Face Pull", "Horizontal Pull", "Pull", "Rear Delts"),
        };

        foreach (var exercise in seedCatalogue)
        {
            exerciseRepository.Insert(exercise);
        }

        var gobletSquat = seedCatalogue.Single(e => e.Name == "Goblet Squat");
        exerciseRepository.UpdateCategory(gobletSquat.Id, "Squat");

        /* SOLUTION (Challenge 3): remove one exercise from the catalogue before it's
         * printed — Face Pull, the seventh seed entry, which nothing below references
         * by index. */
        var facePull = seedCatalogue.Single(e => e.Name == "Face Pull");
        exerciseRepository.DeleteById(facePull.Id);

        var catalogue = exerciseRepository.GetAll();

        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));

        session.AddEntry(new SessionEntry(
            Guid.NewGuid(), catalogue[0], Mode.SetRepPerSide, Laterality.Left,
            done: true, sets: 3, reps: 8, resistance: 20, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0));

        session.AddEntry(new SessionEntry(
            Guid.NewGuid(), catalogue[1], Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 5, reps: 3, resistance: 100, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0));

        session.AddEntry(new SessionEntry(
            Guid.NewGuid(), catalogue[2], Mode.SetTime, Laterality.Right,
            done: false, sets: 4, reps: 0, resistance: 16, resistanceUnit: "kg",
            distanceM: 20, timeMin: 0.5));

        session.AddEntry(new SessionEntry(
            Guid.NewGuid(), catalogue[3], Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 4, reps: 10, resistance: 30, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0));

        var trainingWeek = new TrainingWeek(Guid.NewGuid(), weekNumber: 1, DateOnly.FromDateTime(DateTime.Today));
        trainingWeek.AddSession(session);

        var session2 = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today).AddDays(2));

        session2.AddEntry(new SessionEntry(
            Guid.NewGuid(), catalogue[4], Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 3, reps: 12, resistance: 0, resistanceUnit: "bw",
            distanceM: 0, timeMin: 0));

        session2.AddEntry(new SessionEntry(
            Guid.NewGuid(), catalogue[5], Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 4, reps: 10, resistance: 40, resistanceUnit: "kg",
            distanceM: 0, timeMin: 0));

        trainingWeek.AddSession(session2);

        // NOTE: only the session headers (Id, Date) are persisted here — see
        // AdoSessionRepository. The full in-memory `session`/`session2` objects, with
        // their entries, are what the rest of this demo (TrainingWeek, UserProfile)
        // actually uses.
        sessionRepository.Insert(session);
        sessionRepository.Insert(session2);
        var persistedSessions = sessionRepository.GetAll();

        var user = new User(Guid.NewGuid(), "dean", "dean@example.com");
        var profile = new UserProfile(Guid.NewGuid(), user, "Dean");
        profile.AddSession(session);
        profile.AddSession(session2);

        Console.WriteLine("Tractus.NET — phase-05 domain wiring demo (via EF Core repositories, no SQL in this file)");
        Console.WriteLine("Exercise catalogue:");
        foreach (var exercise in catalogue)
        {
            Console.WriteLine($"  {exercise}");
        }

        Console.WriteLine();
        Console.WriteLine(session);
        Console.WriteLine(session2);
        Console.WriteLine(trainingWeek);

        var totalEntries = trainingWeek.Sessions.Sum(s => s.Entries.Count);
        Console.WriteLine($"TrainingWeek summary: {trainingWeek.Sessions.Count} sessions, {totalEntries} total entries");

        Console.WriteLine(profile);

        Console.WriteLine();
        Console.WriteLine("Sessions round-tripped through EfSessionRepository (entries genuinely persisted, via .Include()):");
        foreach (var persisted in persistedSessions)
        {
            Console.WriteLine($"  Session {persisted.Id} [{persisted.Date}] — {persisted.Entries.Count} entries");
        }

        // SOLUTION (Challenge 5, stretch): SELECT COUNT(*) via the repository, no
        // row-fetching or mapping involved.
        Console.WriteLine($"Session row count (via COUNT(*), no rows fetched): {sessionRepository.Count()}");

        // SOLUTION (phase-05 Challenge 3): retrieve every exercise in a given category
        // via LINQ instead of hand-written SQL.
        Console.WriteLine();
        Console.WriteLine("Exercises in category 'Anti-Rotation / SI':");
        foreach (var exercise in exerciseRepository.FindByCategory("Anti-Rotation / SI"))
        {
            Console.WriteLine($"  {exercise}");
        }

        /* SOLUTION (phase-05 Challenge 5, stretch): delete session2 and confirm — by
         * querying SessionEntries directly, before and after — that the cascade-delete
         * rule configured in TractusDbContext actually removed its entries too, not
         * just the session row itself. */
        var entriesBeforeDelete = sessionRepository.CountEntriesForSession(session2.Id);
        sessionRepository.DeleteById(session2.Id);
        var entriesAfterDelete = sessionRepository.CountEntriesForSession(session2.Id);
        Console.WriteLine();
        Console.WriteLine($"Cascade-delete check: session2 had {entriesBeforeDelete} entries before delete, {entriesAfterDelete} after.");
    }
}
