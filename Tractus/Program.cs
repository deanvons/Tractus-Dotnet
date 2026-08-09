using System.Data.Common;
using Microsoft.Data.Sqlite;
using Tractus.Domain;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: this is still a scaffold — no controllers wired to the domain yet. What follows
 * is phase-01's domain-wiring demo, now backed by phase-02's persistence for the
 * Exercise catalogue specifically. Session, SessionEntry, TrainingWeek, User, and
 * UserProfile are still entirely in-memory — see the phase README's "A note on scope". */
DemoDomainWiring();
app.Run();

static void DemoDomainWiring()
{
    var seedCatalogue = new List<Exercise>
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

    /* NOTE: the exercise catalogue used below doesn't come straight from the in-memory
     * list above anymore — it's seeded into SQLite, then read back out through
     * SelectAllExercises(), so every Exercise object the rest of this demo touches has
     * genuinely round-tripped through a database. A single connection is kept open for
     * the whole sequence — SQLite's ":memory:" database only exists for the lifetime of
     * the connection that created it, so closing it early would delete everything we
     * just inserted before we could read it back. */
    List<Exercise> catalogue;
    try
    {
        using DbConnection connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        RunSchema(connection);
        InsertExercises(connection, seedCatalogue);

        /* SOLUTION (Challenge 3): update one exercise's category after seeding, then
         * select the catalogue again to confirm the change persisted. Goblet Squat was
         * seeded as "Bilateral Lower Body" — this reclassifies it as "Squat" instead. */
        var gobletSquat = seedCatalogue.Single(e => e.Name == "Goblet Squat");
        UpdateExerciseCategory(connection, gobletSquat.Id, "Squat");

        catalogue = SelectAllExercises(connection);
    }
    catch (DbException ex)
    {
        // NOTE: this is the "handle database exceptions" code goal made visible.
        // Nothing in this phase's happy path actually triggers it — SQLite in-memory
        // rarely fails — but the pattern matters more once phase-09 swaps in Postgres,
        // a real network service that genuinely can be unreachable.
        Console.WriteLine($"Database error while seeding the exercise catalogue: {ex.Message}");
        throw;
    }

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

    Console.WriteLine("Tractus.NET — phase-02 domain wiring demo (Exercise catalogue round-tripped through SQLite)");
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

// NOTE: every function below is deliberately still sitting in Program.cs, next to the
// domain-wiring demo it supports. There's no repository, no separation between database
// logic and application logic anywhere in this file — that's phase-03's problem.

static void RunSchema(DbConnection connection)
{
    var schemaPath = Path.Combine(AppContext.BaseDirectory, "schema.sql");
    var schemaSql = File.ReadAllText(schemaPath);

    using DbCommand command = connection.CreateCommand();
    command.CommandText = schemaSql;
    command.ExecuteNonQuery();
}

static void InsertExercises(DbConnection connection, IEnumerable<Exercise> exercises)
{
    foreach (var exercise in exercises)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO exercise (id, name, movement_category, movement_pattern, primary_muscle)
            VALUES (@id, @name, @movement_category, @movement_pattern, @primary_muscle);
            """;

        // NOTE: every value is bound through a parameter — @id, @name, and so on — not
        // concatenated into CommandText. See the phase README's "Why we made this
        // decision" for why that distinction matters.
        AddParameter(command, "@id", exercise.Id.ToString());
        AddParameter(command, "@name", exercise.Name);
        AddParameter(command, "@movement_category", exercise.Category);
        AddParameter(command, "@movement_pattern", exercise.MovementPattern);
        AddParameter(command, "@primary_muscle", exercise.PrimaryMuscle);

        command.ExecuteNonQuery();
    }
}

static List<Exercise> SelectAllExercises(DbConnection connection)
{
    using DbCommand command = connection.CreateCommand();
    command.CommandText = "SELECT id, name, movement_category, movement_pattern, primary_muscle FROM exercise;";

    var results = new List<Exercise>();

    using DbDataReader reader = command.ExecuteReader();
    while (reader.Read())
    {
        results.Add(MapRowToExercise(reader));
    }

    return results;
}

/* Maps a single DbDataReader row back into an Exercise, column by column, entirely by
 * hand. There's no framework translating column names to constructor arguments here —
 * every column is read by name and passed to Exercise's constructor explicitly.
 * phase-05 replaces this entire function with a single EF Core LINQ query. */
static Exercise MapRowToExercise(DbDataReader reader)
{
    var id = Guid.Parse(reader.GetString(reader.GetOrdinal("id")));
    var name = reader.GetString(reader.GetOrdinal("name"));
    var category = reader.GetString(reader.GetOrdinal("movement_category"));
    var movementPattern = reader.GetString(reader.GetOrdinal("movement_pattern"));
    var primaryMuscle = reader.GetString(reader.GetOrdinal("primary_muscle"));

    return new Exercise(id, name, category, movementPattern, primaryMuscle);
}

static void AddParameter(DbCommand command, string name, string value)
{
    var parameter = command.CreateParameter();
    parameter.ParameterName = name;
    parameter.Value = value;
    command.Parameters.Add(parameter);
}

// SOLUTION (Challenge 3): a parameterized UPDATE, the same pattern as InsertExercises
// but for a single column on a single row, identified by id.
static void UpdateExerciseCategory(DbConnection connection, Guid exerciseId, string newCategory)
{
    using DbCommand command = connection.CreateCommand();
    command.CommandText = "UPDATE exercise SET movement_category = @movement_category WHERE id = @id;";

    AddParameter(command, "@movement_category", newCategory);
    AddParameter(command, "@id", exerciseId.ToString());

    command.ExecuteNonQuery();
}
