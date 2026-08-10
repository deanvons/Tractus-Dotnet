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
builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<DomainWiringDemo>();
builder.Services.AddScoped<ICatalogueSummary, CatalogueSummary>();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: this is still a scaffold — no controllers wired to the domain yet.
 * ExerciseRepository/SessionRepository (phase-06's generic-base-backed classes) replace
 * EfExerciseRepository/EfSessionRepository here, and every call below is now awaited —
 * see DomainWiringDemo.RunAsync(). */
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TractusDbContext>();
    dbContext.Database.EnsureCreated();

    var demo = scope.ServiceProvider.GetRequiredService<DomainWiringDemo>();
    await demo.RunAsync();

    var summary = scope.ServiceProvider.GetRequiredService<ICatalogueSummary>();
    Console.WriteLine($"Catalogue summary: {await summary.DescribeAsync()}");
}

/* A second, independent scope — same lesson as phase-04, still true with EF Core and the
 * generic repository base in the picture: this scope gets its own TractusDbContext and
 * its own ExerciseRepository, but both are configured against the same singleton
 * DbConnection, so GetAllAsync() still sees every row the first scope inserted. */
using (var secondScope = app.Services.CreateScope())
{
    var secondScopeExerciseRepository = secondScope.ServiceProvider.GetRequiredService<IExerciseRepository>();
    var rowsSeenFromSecondScope = await secondScopeExerciseRepository.GetAllAsync();
    Console.WriteLine($"Second scope sees {rowsSeenFromSecondScope.Count} exercise rows (same singleton connection).");
}

app.Run();
