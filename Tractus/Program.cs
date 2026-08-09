using Tractus.Domain;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: this is still a scaffold — no persistence, no controllers wired to the domain
 * yet. What follows is phase-01's "Demonstrate object relationships by wiring domain
 * classes together" code goal, made concrete: build an Exercise catalogue, log a Session
 * against it, group the session into a TrainingWeek, and attach it to a UserProfile —
 * entirely in memory. Every object below disappears the moment the app stops running;
 * phase-02 is where that stops being true. */
DemoDomainWiring();
app.Run();

static void DemoDomainWiring()
{
    var catalogue = new List<Exercise>
    {
        new(Guid.NewGuid(), "Half Kneel Press", "Vertical Push", "Press", "Shoulders"),
        new(Guid.NewGuid(), "Trap Bar Deadlift", "Hinge Power", "Hinge", "Posterior Chain"),
        new(Guid.NewGuid(), "Suitcase Carry", "Anti-Rotation / SI", "Carry", "Obliques"),
        /* SOLUTION (Challenge 3): three more catalogue entries covering movement
         * patterns not already represented above — a pull, an anti-rotation press,
         * and a squat. */
        new(Guid.NewGuid(), "Chest Supported Row", "Horizontal Pull", "Pull", "Upper Back"),
        new(Guid.NewGuid(), "Pallof Press", "Anti-Rotation / SI", "Anti-Rotation", "Core"),
        new(Guid.NewGuid(), "Goblet Squat", "Bilateral Lower Body", "Squat", "Quadriceps"),
    };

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

    // SOLUTION (Challenge 3): wire one of the new catalogue entries into a new
    // SessionEntry on the existing session.
    session.AddEntry(new SessionEntry(
        Guid.NewGuid(), catalogue[3], Mode.SetRep, Laterality.Bilateral,
        done: false, sets: 4, reps: 10, resistance: 30, resistanceUnit: "kg",
        distanceM: 0, timeMin: 0));

    var trainingWeek = new TrainingWeek(Guid.NewGuid(), weekNumber: 1, DateOnly.FromDateTime(DateTime.Today));
    trainingWeek.AddSession(session);

    /* SOLUTION (Challenge 5, stretch): a second session in the same training week,
     * plus a summary of how many sessions and total entries the week contains. The
     * summary is computed here in Program.cs, not as a new method on TrainingWeek —
     * at this stage Program.cs is still where all cross-object logic lives (that's
     * exactly the pain phase-07's service layer exists to fix later), so putting it
     * on TrainingWeek would be reaching for structure this phase hasn't earned yet. */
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

    var user = new User(Guid.NewGuid(), "dean", "dean@example.com");
    var profile = new UserProfile(Guid.NewGuid(), user, "Dean");
    profile.AddSession(session);
    profile.AddSession(session2);

    Console.WriteLine("Tractus.NET — phase-01 domain wiring demo");
    Console.WriteLine("Exercise catalogue:");
    foreach (var exercise in catalogue)
    {
        Console.WriteLine($"  {exercise}");
    }

    Console.WriteLine();
    Console.WriteLine(session);
    Console.WriteLine(session2);
    Console.WriteLine(trainingWeek);

    // SOLUTION (Challenge 5, stretch): summary line for the training week.
    var totalEntries = trainingWeek.Sessions.Sum(s => s.Entries.Count);
    Console.WriteLine($"TrainingWeek summary: {trainingWeek.Sessions.Count} sessions, {totalEntries} total entries");

    Console.WriteLine(profile);
}
