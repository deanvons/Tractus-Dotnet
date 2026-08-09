using System.Data.Common;
using Microsoft.Data.Sqlite;
using Tractus;
using Tractus.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

/* NOTE: this is still a scaffold — no controllers wired to the domain yet. Compare this
 * file's length to phase-02's version of it: this is what a composition root looks
 * like — the one place concrete types (SqliteConnection, AdoExerciseRepository,
 * AdoSessionRepository) get named at all. Everything below only ever depends on the
 * IExerciseRepository/ISessionRepository interfaces. */
using DbConnection connection = new SqliteConnection("Data Source=:memory:");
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

// NOTE: manual dependency injection — these two repositories are constructed here, once,
// and passed into DomainWiringDemo's constructor by hand. phase-04 automates the "by
// hand" part with a container; it doesn't change what's happening here.
IExerciseRepository exerciseRepository = new AdoExerciseRepository(connection);
ISessionRepository sessionRepository = new AdoSessionRepository(connection);

var demo = new DomainWiringDemo(exerciseRepository, sessionRepository);
demo.Run();

app.Run();

static void RunSchema(DbConnection connection)
{
    var schemaPath = Path.Combine(AppContext.BaseDirectory, "schema.sql");
    var schemaSql = File.ReadAllText(schemaPath);

    using DbCommand command = connection.CreateCommand();
    command.CommandText = schemaSql;
    command.ExecuteNonQuery();
}
