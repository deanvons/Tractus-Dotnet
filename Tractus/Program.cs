using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tractus;
using Tractus.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

/* NOTE: AddSingleton here, not AddScoped — unchanged reasoning from phase-04. SQLite's
 * ":memory:" database only exists for the lifetime of the one connection that created
 * it, so this app needs exactly one connection, alive for the whole process. See the
 * phase-04 README's "A note on the DbConnection lifetime" for the full argument — it
 * still applies, even though EF Core is now what talks to this connection instead of
 * raw ADO.NET code. */
builder.Services.AddSingleton<DbConnection>(_ =>
{
    var connection = new SqliteConnection("Data Source=:memory:");
    connection.Open();
    return connection;
});

/* AddDbContext registers TractusDbContext itself as Scoped — EF Core's own idiomatic
 * default, and the same lifetime the repositories below use. Every scope gets its own
 * DbContext instance, but every DbContext instance is configured against the same
 * singleton DbConnection above, so they all talk to the same in-memory database. */
builder.Services.AddDbContext<TractusDbContext>((serviceProvider, options) =>
{
    options.UseSqlite(serviceProvider.GetRequiredService<DbConnection>());
});

// NOTE: AddScoped is the idiomatic repository lifetime — one instance per scope, the
// same lifetime a real per-request unit of work will use once phase-08 adds controllers.
builder.Services.AddScoped<IExerciseRepository, EfExerciseRepository>();
builder.Services.AddScoped<ISessionRepository, EfSessionRepository>();
builder.Services.AddScoped<DomainWiringDemo>();
builder.Services.AddScoped<ICatalogueSummary, CatalogueSummary>();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: this is still a scaffold — no controllers wired to the domain yet. Compare this
 * file to phase-04's version: RunSchema() and schema.sql are gone.
 * context.Database.EnsureCreated() generates the schema from the EF Core model instead
 * — a phase-05-only stand-in; phase-09 replaces it with real EF Core Migrations. */
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TractusDbContext>();
    dbContext.Database.EnsureCreated();

    var demo = scope.ServiceProvider.GetRequiredService<DomainWiringDemo>();
    demo.Run();

    var summary = scope.ServiceProvider.GetRequiredService<ICatalogueSummary>();
    Console.WriteLine($"Catalogue summary: {summary.Describe()}");
}

/* A second, independent scope — same lesson as phase-04, still true with EF Core in the
 * picture: this scope gets its own TractusDbContext and its own EfExerciseRepository,
 * but both are configured against the same singleton DbConnection, so GetAll() still
 * sees every row the first scope inserted. */
using (var secondScope = app.Services.CreateScope())
{
    var secondScopeExerciseRepository = secondScope.ServiceProvider.GetRequiredService<IExerciseRepository>();
    var rowsSeenFromSecondScope = secondScopeExerciseRepository.GetAll();
    Console.WriteLine($"Second scope sees {rowsSeenFromSecondScope.Count} exercise rows (same singleton connection).");
}

app.Run();
