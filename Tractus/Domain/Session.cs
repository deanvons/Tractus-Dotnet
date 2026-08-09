namespace Tractus.Domain;

/* Represents a single training session on a given date.
 *
 * A session is a container for SessionEntry objects — each entry is a planned or
 * completed exercise. Entries are added individually via AddEntry() rather than set
 * wholesale, which reflects how a session is built up in practice.
 *
 * The entries list is exposed as IReadOnlyList<SessionEntry> to prevent external
 * mutation — all changes go through AddEntry(). This is a deliberate boundary that will
 * matter more once persistence is introduced in phase-02. */
public class Session
{
    // Id and Date are readonly — a session's identity and when it occurs do not change
    // after construction.
    private readonly Guid id;
    private readonly DateOnly date;

    /* entries is readonly — the list reference never changes — but the list itself is
     * mutable via AddEntry(). readonly on a collection field means the reference can't
     * be swapped out, not that the list is frozen. Exposing it as IReadOnlyList<T>
     * through the Entries property is what actually prevents external code from adding
     * or removing entries directly — all mutations go through AddEntry(). */
    private readonly List<SessionEntry> entries;

    public Session(Guid id, DateOnly date)
    {
        this.id = id;
        this.date = date;
        entries = new List<SessionEntry>();
    }

    public void AddEntry(SessionEntry entry) => entries.Add(entry);

    public Guid Id => id;
    public DateOnly Date => date;
    public IReadOnlyList<SessionEntry> Entries => entries.AsReadOnly();

    public override string ToString()
    {
        var lines = entries.Select(e => e.ToString());
        return $"Session [{date}]{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
    }
}
