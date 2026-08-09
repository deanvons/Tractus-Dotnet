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

    var trainingWeek = new TrainingWeek(Guid.NewGuid(), weekNumber: 1, DateOnly.FromDateTime(DateTime.Today));
    trainingWeek.AddSession(session);

    var user = new User(Guid.NewGuid(), "dean", "dean@example.com");
    var profile = new UserProfile(Guid.NewGuid(), user, "Dean");
    profile.AddSession(session);

    Console.WriteLine("Tractus.NET — phase-01 domain wiring demo");
    Console.WriteLine("Exercise catalogue:");
    foreach (var exercise in catalogue)
    {
        Console.WriteLine($"  {exercise}");
    }

    Console.WriteLine();
    Console.WriteLine(session);
    Console.WriteLine(trainingWeek);
    Console.WriteLine(profile);
}
