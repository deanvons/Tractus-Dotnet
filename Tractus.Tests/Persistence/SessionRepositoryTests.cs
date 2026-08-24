using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus.Tests.Persistence;

/* Repository tests against a real (if throwaway) relational database — SQLite in-memory,
 * not EF Core's InMemory provider. Same reasoning phase-plan.md's own open question #3
 * already settled for the app itself: InMemory doesn't enforce foreign keys or
 * constraints the way a real database does, and this test class exists specifically to
 * pin down a bug (AddEntryAsync's phase-07 fix) that was ABOUT how EF Core's change
 * tracker behaves against a real database — a fake provider that skips that behavior
 * couldn't prove anything about it.
 *
 * Each test opens its own SqliteConnection ("Filename=:memory:") and keeps it open for
 * the test's lifetime — SQLite's in-memory database only exists as long as the
 * connection that created it stays open, so closing early would drop everything.
 * EnsureCreated() builds the schema directly from TractusDbContext's model (the same
 * OnModelCreating Fluent API configuration the real app uses) — not Migrate(), since the
 * scaffolded migrations are Npgsql-specific and were never meant to run against SQLite. */
public class SessionRepositoryTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly TractusDbContext context;
    private readonly SessionRepository sessionRepository;

    public SessionRepositoryTests()
    {
        connection = new SqliteConnection("Filename=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TractusDbContext>()
            .UseSqlite(connection)
            .Options;

        context = new TractusDbContext(options);
        context.Database.EnsureCreated();

        sessionRepository = new SessionRepository(context);
    }

    public void Dispose()
    {
        context.Dispose();
        connection.Dispose();
    }

    private static Exercise SampleExercise() =>
        new(Guid.NewGuid(), "Goblet Squat", "Squat", "Squat", "Quadriceps", MovementPredictability.Controlled);

    /* NOTE (phase-15): pins down the phase-07 bug fix. SessionService.AddEntryToSessionAsync()
     * calls session.AddEntry(entry) — a domain-level operation that wires the new entry
     * into an already-tracked Session's Entries collection in memory — then persists via
     * AddEntryAsync(), NOT the inherited Update(session). The original bug: calling
     * Update(session) here made EF Core's change tracker mark the new entry Modified
     * instead of Added (it already had a client-generated Guid key, and Update() has no
     * way to tell a fresh key from an existing one), producing an UPDATE for a row that
     * was never inserted — DbUpdateConcurrencyException, "expected to affect 1 row,
     * affected 0." This test would have failed loudly against that original
     * implementation; it passes against the fix. */
    [Fact]
    public async Task AddEntryAsync_PersistsNewEntryOnAlreadyTrackedSession()
    {
        var exercise = SampleExercise();
        await context.Exercises.AddAsync(exercise);
        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));
        await context.Sessions.AddAsync(session);
        await context.SaveChangesAsync();

        var entry = new SessionEntry(Guid.NewGuid(), exercise, Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 3, reps: 10, resistance: 20, resistanceUnit: "kg", distanceM: 0, timeMin: 0);
        session.AddEntry(entry);

        await sessionRepository.AddEntryAsync(entry);

        // Reload through a fresh query — not the same tracked instances — to prove the
        // entry actually reached the database, not just this test's in-memory objects.
        var reloaded = await context.Sessions
            .Include(s => s.Entries)
            .SingleAsync(s => s.Id == session.Id);

        Assert.Single(reloaded.Entries);
        Assert.Equal(entry.Id, reloaded.Entries[0].Id);
        Assert.Equal(3, reloaded.Entries[0].Sets);
    }

    /* NOTE (phase-15): pins down the eager-loading behavior the phase-05 README's "What
     * this phase revealed" warns about — GetAllAsync() overrides the generic base
     * specifically to .Include(Entries).ThenInclude(Exercise). Without that override, a
     * Session's Entries would come back empty here, silently, no exception — this test
     * fails loudly instead if that override is ever removed or its Include chain
     * shortened. */
    [Fact]
    public async Task GetAllAsync_EagerLoadsEntriesAndTheirExercise()
    {
        var exercise = SampleExercise();
        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));
        var entry = new SessionEntry(Guid.NewGuid(), exercise, Mode.SetRep, Laterality.Bilateral,
            done: false, sets: 5, reps: 5, resistance: 40, resistanceUnit: "kg", distanceM: 0, timeMin: 0);
        session.AddEntry(entry);

        await context.Exercises.AddAsync(exercise);
        await context.Sessions.AddAsync(session);
        await context.SessionEntries.AddAsync(entry);
        await context.SaveChangesAsync();

        // A brand-new context — not the one that just wrote this data — so the result
        // can only come from an actual eager-loading query, never from data EF Core
        // already happened to have in memory.
        await using var freshContext = new TractusDbContext(
            new DbContextOptionsBuilder<TractusDbContext>().UseSqlite(connection).Options);
        var freshRepository = new SessionRepository(freshContext);

        var results = await freshRepository.GetAllAsync();

        var loaded = Assert.Single(results);
        var loadedEntry = Assert.Single(loaded.Entries);
        Assert.Equal("Goblet Squat", loadedEntry.Exercise.Name);
    }
}
