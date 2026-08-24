using System.Data.Common;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tractus;
using Tractus.Persistence;
using Tractus.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

/* NOTE (phase-08): without JsonStringEnumConverter, System.Text.Json serializes every
 * enum (Mode, Laterality, MovementPredictability, SiRiskLevel) as its underlying int —
 * "movementPredictability": 0 instead of "Controlled". Every request/response DTO in
 * this branch carries at least one enum, so this isn't optional: without it, a client
 * can't send "Controlled" as a string at all — the default binder rejects it. */
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// NOTE (phase-08): registers GlobalExceptionHandler as the handler app.UseExceptionHandler()
// invokes below. AddProblemDetails() is what lets ASP.NET Core's own default error
// responses (for exceptions this handler doesn't recognize) share the same JSON shape.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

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

// NOTE: AddScoped is the idiomatic repository lifetime — one instance per scope, now
// genuinely one instance per HTTP request, the lifetime this was always building toward.
builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();

// NOTE (phase-07): the service layer sits between the repositories above and the
// controllers below — no [Service]-equivalent attribute needed, same
// explicit-registration pattern used for repositories since phase-04.
builder.Services.AddScoped<IExerciseService, ExerciseService>();
builder.Services.AddScoped<ISessionService, SessionService>();

var app = builder.Build();

// NOTE (phase-08): must come before UseHttpsRedirection()/MapControllers() to actually
// catch exceptions those stages might throw.
app.UseExceptionHandler();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE (phase-08): DomainWiringDemo and CatalogueSummary are gone — this scope now only
 * exists to build the schema once at startup, the same job it always did underneath the
 * console-harness demo. Every HTTP request that follows gets its own scope, created
 * implicitly by ASP.NET Core, the same way this explicit one was created by hand in
 * every phase since phase-04. */
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TractusDbContext>();
    dbContext.Database.EnsureCreated();
}

app.Run();
