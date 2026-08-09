using System.Data.Common;
using Tractus.Domain;

namespace Tractus.Persistence;

/* The only class in this codebase that knows Exercise is backed by SQL. Everything here
 * is the same ADO.NET code phase-02 wrote directly in Program.cs — InsertExercises(),
 * SelectAllExercises(), MapRowToExercise(), UpdateExerciseCategory() — moved onto a
 * class that holds its DbConnection once, in the constructor, instead of threading it
 * through every function call. */
public class AdoExerciseRepository : IExerciseRepository
{
    private readonly DbConnection connection;

    public AdoExerciseRepository(DbConnection connection)
    {
        this.connection = connection;
    }

    public IReadOnlyList<Exercise> GetAll()
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, movement_category, movement_pattern, primary_muscle FROM exercise;";

        var results = new List<Exercise>();

        using DbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(MapRow(reader));
        }

        return results;
    }

    public void Insert(Exercise exercise)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO exercise (id, name, movement_category, movement_pattern, primary_muscle)
            VALUES (@id, @name, @movement_category, @movement_pattern, @primary_muscle);
            """;

        AddParameter(command, "@id", exercise.Id.ToString());
        AddParameter(command, "@name", exercise.Name);
        AddParameter(command, "@movement_category", exercise.Category);
        AddParameter(command, "@movement_pattern", exercise.MovementPattern);
        AddParameter(command, "@primary_muscle", exercise.PrimaryMuscle);

        command.ExecuteNonQuery();
    }

    public void UpdateCategory(Guid exerciseId, string newCategory)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE exercise SET movement_category = @movement_category WHERE id = @id;";

        AddParameter(command, "@movement_category", newCategory);
        AddParameter(command, "@id", exerciseId.ToString());

        command.ExecuteNonQuery();
    }

    // SOLUTION (Challenge 3): same parameterized shape as UpdateCategory, a DELETE
    // instead of an UPDATE.
    public void DeleteById(Guid exerciseId)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM exercise WHERE id = @id;";

        AddParameter(command, "@id", exerciseId.ToString());

        command.ExecuteNonQuery();
    }

    /* Maps a single DbDataReader row back into an Exercise, entirely by hand — the same
     * mapping phase-02 wrote once and used from a single function. Here it's written
     * once and used from every method on this class, which is as far as this phase
     * takes reuse. phase-05 replaces this method entirely with EF Core. */
    private static Exercise MapRow(DbDataReader reader)
    {
        var id = Guid.Parse(reader.GetString(reader.GetOrdinal("id")));
        var name = reader.GetString(reader.GetOrdinal("name"));
        var category = reader.GetString(reader.GetOrdinal("movement_category"));
        var movementPattern = reader.GetString(reader.GetOrdinal("movement_pattern"));
        var primaryMuscle = reader.GetString(reader.GetOrdinal("primary_muscle"));

        return new Exercise(id, name, category, movementPattern, primaryMuscle);
    }

    // NOTE: identical to AdoSessionRepository's AddParameter below — see Challenge 4.
    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
