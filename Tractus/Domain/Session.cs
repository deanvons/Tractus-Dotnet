namespace Tractus.Domain;

/* Represents a single training session on a given date.
 *
 * A session is a container for SessionEntry objects — each entry is a planned or
 * completed exercise. Entries are added individually via AddEntry() rather than set
 * wholesale, which reflects how a session is built up in practice.
 *
 * The entries list is exposed as IReadOnlyList<SessionEntry> to prevent external
 * mutation — all changes go through AddEntry(). Since phase-05, entries are genuinely
 * persisted: TractusDbContext configures the private `entries` field below as this
 * relationship's backing field directly, so EF Core populates it the same way AddEntry()
 * does — by adding to the list — without needing a public setter anywhere. */
public class Session
{
    // Id and Date are private-set auto-properties — see the phase-05 README for why
    // phase-01's readonly fields became mutable-in-principle, immutable-in-practice
    // properties instead.
    public Guid Id { get; private set; }
    public DateOnly Date { get; private set; }

    /* entries is the backing field EF Core populates directly for the Entries
     * navigation (see TractusDbContext.OnModelCreating). The list reference itself
     * never changes after construction — only its contents do, via AddEntry() or via
     * EF Core materializing rows into it. */
    private readonly List<SessionEntry> entries = new();

    public Session(Guid id, DateOnly date)
    {
        Id = id;
        Date = date;
    }

    // NOTE: EF Core materialization constructor.
    private Session()
    {
    }

    public void AddEntry(SessionEntry entry) => entries.Add(entry);

    // SOLUTION (phase-07 Challenge 3): the inverse of AddEntry() — same "mutation goes
    // through a named method, never the raw list" boundary.
    public void RemoveEntry(SessionEntry entry) => entries.Remove(entry);

    public IReadOnlyList<SessionEntry> Entries => entries.AsReadOnly();

    public override string ToString()
    {
        var lines = entries.Select(e => e.ToString());
        return $"Session [{Date}]{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
    }
}
