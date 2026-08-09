using System.Data.Common;
using Microsoft.Data.Sqlite;
using Tractus;
using Tractus.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

/* NOTE: AddSingleton here, not AddScoped — this is a deliberate exception, not the
 * pattern to copy elsewhere. SQLite's ":memory:" database only exists for the lifetime
 * of the one connection that created it (see phase-02's README), so this app needs
 * exactly one connection, alive for the whole process. Sharing one mutable connection
 * across concurrent requests would be a real concurrency bug in a multi-request app —
 * see the phase-04 README's "A note on the DbConnection lifetime" for the full
 * reasoning. The schema is applied inside this factory, so it only ever runs once, the
 * first time the container needs to construct the singleton. */
builder.Services.AddSingleton<DbConnection>(_ =>
{
    var connection = new SqliteConnection("Data Source=:memory:");
    connection.Open();

    try
    {
        RunSchema(connection);
    }
    catch (DbException ex)
    {
        Console.WriteLine($"Database error while running schema.sql: {ex.Message}");
        throw;
    }

    return connection;
});

// NOTE: AddScoped is the idiomatic repository lifetime — one instance per scope, the
// same lifetime a real per-request unit of work will use once phase-08 adds controllers.
builder.Services.AddScoped<IExerciseRepository, AdoExerciseRepository>();
builder.Services.AddScoped<ISessionRepository, AdoSessionRepository>();
builder.Services.AddScoped<DomainWiringDemo>();

// SOLUTION (Challenge 3): a second service, registered and resolved the same way.
builder.Services.AddScoped<ICatalogueSummary, CatalogueSummary>();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: this is still a scaffold — no controllers wired to the domain yet. Compare this
 * file to phase-03's version: there is no `new AdoExerciseRepository(...)` or
 * `new DomainWiringDemo(...)` anywhere here anymore. The container reads
 * DomainWiringDemo's constructor, resolves IExerciseRepository and ISessionRepository
 * (which in turn resolves DbConnection), and hands back a fully-constructed instance —
 * entirely from the four registration lines above. A scope is created explicitly here
 * because there's no HTTP request yet to create one implicitly. */
using (var scope = app.Services.CreateScope())
{
    var demo = scope.ServiceProvider.GetRequiredService<DomainWiringDemo>();
    demo.Run();

    // SOLUTION (Challenge 3): resolved alongside DomainWiringDemo, from the same scope.
    var summary = scope.ServiceProvider.GetRequiredService<ICatalogueSummary>();
    Console.WriteLine($"Catalogue summary: {summary.Describe()}");
}

/* SOLUTION (Challenge 5, stretch): a second, independent scope. IExerciseRepository is
 * AddScoped, so this scope gets its own AdoExerciseRepository instance — a different
 * object from the one the first scope used. But GetAll() still sees every row the first
 * scope inserted, because DbConnection is AddSingleton: every scope's repository is
 * constructed with a reference to the exact same open connection, pointed at the exact
 * same in-memory database. Scoping the repository changes which object handles the call;
 * it doesn't change which database that object talks to. */
using (var secondScope = app.Services.CreateScope())
{
    var secondScopeExerciseRepository = secondScope.ServiceProvider.GetRequiredService<IExerciseRepository>();
    var rowsSeenFromSecondScope = secondScopeExerciseRepository.GetAll();
    Console.WriteLine($"Second scope sees {rowsSeenFromSecondScope.Count} exercise rows (same singleton connection).");
}

app.Run();

static void RunSchema(DbConnection connection)
{
    var schemaPath = Path.Combine(AppContext.BaseDirectory, "schema.sql");
    var schemaSql = File.ReadAllText(schemaPath);

    using DbCommand command = connection.CreateCommand();
    command.CommandText = schemaSql;
    command.ExecuteNonQuery();
}
