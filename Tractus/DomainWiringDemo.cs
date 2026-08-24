using Tractus.Domain;
using Tractus.Services;

namespace Tractus;

/* Everything phase-01/phase-02's DemoDomainWiring() did, minus every line of SQL — and,
 * since phase-07, minus every direct repository call too. This class's constructor takes
 * IExerciseService and ISessionService, never IExerciseRepository or ISessionRepository —
 * "repositories used exclusively from within services" means exactly this: the
 * presentation layer has no repository dependency anywhere in this file. */
public class DomainWiringDemo
{
    private readonly IExerciseService exerciseService;
    private readonly ISessionService sessionService;

    public DomainWiringDemo(IExerciseService exerciseService, ISessionService sessionService)
    {
        this.exerciseService = exerciseService;
        this.sessionService = sessionService;
    }

    public async Task RunAsync()
    {
        var seedCatalogue = new List<Exercise>
        {
            new(Guid.NewGuid(), "Half Kneel Press", "Vertical Push", "Press", "Shoulders", MovementPredictability.Controlled),
            new(Guid.NewGuid(), "Trap Bar Deadlift", "Hinge Power", "Hinge", "Posterior Chain", MovementPredictability.Controlled),
            new(Guid.NewGuid(), "Suitcase Carry", "Anti-Rotation / SI", "Carry", "Obliques", MovementPredictability.Dynamic),
            new(Guid.NewGuid(), "Chest Supported Row", "Horizontal Pull", "Pull", "Upper Back", MovementPredictability.Controlled),
            new(Guid.NewGuid(), "Pallof Press", "Anti-Rotation / SI", "Anti-Rotation", "Core", MovementPredictability.Controlled),
            new(Guid.NewGuid(), "Goblet Squat", "Bilateral Lower Body", "Squat", "Quadriceps", MovementPredictability.Controlled),
            /* SOLUTION (phase-01 Challenge 3): a seventh catalogue entry, seeded and then
             * deleted below, deliberately never wired into a SessionEntry so removing
             * it doesn't disturb the catalogue[n] indices the session-building code
             * further down still relies on. */
            new(Guid.NewGuid(), "Face Pull", "Horizontal Pull", "Pull", "Rear Delts", MovementPredictability.Controlled),
        };

        foreach (var exercise in seedCatalogue)
        {
            await exerciseService.AddAsync(exercise);
        }

        var gobletSquat = seedCatalogue.Single(e => e.Name == "Goblet Squat");
        await exerciseService.UpdateCategoryAsync(gobletSquat.Id, "Squat");

        // SOLUTION (phase-01 Challenge 3): Face Pull is already tracked, so Delete() can
        // take it directly — no need to re-fetch.
        var facePull = seedCatalogue.Single(e => e.Name == "Face Pull");
        exerciseService.Delete(facePull);

        var catalogue = await exerciseService.GetAllAsync();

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

        await sessionService.AddAsync(session);
        await sessionService.AddAsync(session2);

        /* This is the cross-entity operation the phase-07 README is about: loads
         * `session` and the Pallof Press exercise from two different repositories
         * (inside SessionService), builds a new SessionEntry referencing both, and
         * saves — logic that couldn't live in ExerciseService or ISessionRepository
         * alone. */
        var pallofPress = catalogue.Single(e => e.Name == "Pallof Press");
        await sessionService.AddEntryToSessionAsync(
            session.Id, pallofPress.Id, Mode.SetRepPerSide, Laterality.Right,
            sets: 3, reps: 10, resistance: 8, resistanceUnit: "kg", distanceM: 0, timeMin: 0);

        var persistedSessions = await sessionService.GetAllAsync();

        var user = new User(Guid.NewGuid(), "dean", "dean@example.com");
        var profile = new UserProfile(Guid.NewGuid(), user, "Dean");
        profile.AddSession(session);
        profile.AddSession(session2);

        Console.WriteLine("Tractus.NET — phase-07 domain wiring demo (via services, no repository calls in this file)");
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
        Console.WriteLine("Sessions round-tripped through SessionService (entries genuinely persisted, via .Include()):");
        foreach (var persisted in persistedSessions)
        {
            Console.WriteLine($"  Session {persisted.Id} [{persisted.Date}] — {persisted.Entries.Count} entries");
        }

        Console.WriteLine($"Session row count (via COUNT(*), no rows fetched): {await sessionService.CountAsync()}");

        // SOLUTION (phase-05 Challenge 3): retrieve every exercise in a given category
        // via LINQ instead of hand-written SQL.
        Console.WriteLine();
        Console.WriteLine("Exercises in category 'Anti-Rotation / SI':");
        foreach (var exercise in await exerciseService.FindByCategoryAsync("Anti-Rotation / SI"))
        {
            Console.WriteLine($"  {exercise}");
        }

        // SiRisk and trunk load — derived, never stored, computed fresh here.
        Console.WriteLine();
        Console.WriteLine($"SiRisk per entry in session {session.Id}:");
        foreach (var entry in session.Entries)
        {
            Console.WriteLine($"  {entry.Exercise.Name,-22} Laterality={entry.Laterality,-9} Predictability={entry.Exercise.MovementPredictability,-13} SiRisk={sessionService.ComputeSiRisk(entry)}");
        }
        Console.WriteLine($"Session trunk load (sum of Resistance across 'Anti-Rotation / SI' entries): {sessionService.ComputeSessionTrunkLoad(session)}");

        // SOLUTION (phase-07 Challenge 5, stretch): the full SiRisk picture for a
        // session, grouped by level.
        Console.WriteLine();
        Console.WriteLine("SiRisk summary for session:");
        foreach (var (level, count) in await sessionService.SummarizeSiRiskAsync(session.Id))
        {
            Console.WriteLine($"  {level}: {count}");
        }

        /* SOLUTION (phase-07 Challenge 3): remove the entry AddEntryToSessionAsync()
         * just added, and confirm the session's entry count drops back down. */
        var pallofPressEntry = session.Entries.Single(e => e.Exercise.Name == "Pallof Press" && e.Laterality == Laterality.Right);
        var entryCountBeforeRemove = session.Entries.Count;
        await sessionService.RemoveEntryFromSessionAsync(session.Id, pallofPressEntry.Id);
        Console.WriteLine();
        Console.WriteLine($"RemoveEntryFromSessionAsync: session had {entryCountBeforeRemove} entries in memory before removal; {await sessionService.CountEntriesForSessionAsync(session.Id)} entries persisted after.");

        /* SOLUTION (phase-05 Challenge 5, stretch): delete session2 and confirm — by
         * querying SessionEntries directly, before and after — that the cascade-delete
         * rule configured in TractusDbContext actually removed its entries too, not
         * just the session row itself. session2 is already tracked, so Delete() can
         * take it directly. */
        var entriesBeforeDelete = await sessionService.CountEntriesForSessionAsync(session2.Id);
        sessionService.Delete(session2);
        var entriesAfterDelete = await sessionService.CountEntriesForSessionAsync(session2.Id);
        Console.WriteLine();
        Console.WriteLine($"Cascade-delete check: session2 had {entriesBeforeDelete} entries before delete, {entriesAfterDelete} after.");
    }
}
