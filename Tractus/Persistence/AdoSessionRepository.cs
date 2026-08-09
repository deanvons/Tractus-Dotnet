using System.Data.Common;
using Tractus.Domain;

namespace Tractus.Persistence;

/* DELIBERATE: this repository only persists a session's Id and Date — the `session`
 * table has no columns for entries at all. GetAll() reconstructs each Session with an
 * empty Entries list every time; nothing here pretends otherwise. Persisting entries
 * would mean designing a foreign-key relationship and a second row shape before the
 * repository pattern itself has been shown even once — see the phase-03 README. */
public class AdoSessionRepository : ISessionRepository
{
    private readonly DbConnection connection;

    public AdoSessionRepository(DbConnection connection)
    {
        this.connection = connection;
    }

    public IReadOnlyList<Session> GetAll()
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, date FROM session;";

        var results = new List<Session>();

        using DbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(MapRow(reader));
        }

        return results;
    }

    public void Insert(Session session)
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = "INSERT INTO session (id, date) VALUES (@id, @date);";

        AddParameter(command, "@id", session.Id.ToString());
        AddParameter(command, "@date", session.Date.ToString("O"));

        command.ExecuteNonQuery();
    }

    // SOLUTION (Challenge 5, stretch): SELECT COUNT(*) instead of SELECT * — no row
    // fetching, no mapping, just the number.
    public int Count()
    {
        using DbCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM session;";

        var count = command.ExecuteScalar();
        return Convert.ToInt32(count);
    }

    // NOTE: only Id and Date are read back — the resulting Session has no entries.
    private static Session MapRow(DbDataReader reader)
    {
        var id = Guid.Parse(reader.GetString(reader.GetOrdinal("id")));
        var date = DateOnly.Parse(reader.GetString(reader.GetOrdinal("date")));

        return new Session(id, date);
    }

    // NOTE: identical to AdoExerciseRepository's AddParameter above — see Challenge 4.
    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
