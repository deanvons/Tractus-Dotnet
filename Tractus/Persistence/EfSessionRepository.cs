using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

/* Compare this to AdoSessionRepository from phase-03/04, which only ever persisted a
 * session's Id and Date. SessionEntry is a real EF Core entity now, so this class
 * persists — and reads back — the whole graph. */
public class EfSessionRepository : ISessionRepository
{
    private readonly TractusDbContext context;

    public EfSessionRepository(TractusDbContext context)
    {
        this.context = context;
    }

    /* .Include(s => s.Entries).ThenInclude(e => e.Exercise) is eager loading — without
     * it, every Session here would come back with an empty Entries list, silently, no
     * exception. See the phase-05 README's "What this phase revealed" for why that's a
     * sharper foot-gun than it sounds. */
    public IReadOnlyList<Session> GetAll() =>
        context.Sessions
            .Include(session => session.Entries)
            .ThenInclude(entry => entry.Exercise)
            .ToList();

    public void Insert(Session session)
    {
        /* NOTE: Add() tracks the whole reachable graph — Session and every SessionEntry
         * already wired into it via AddEntry(). Each entry's Exercise doesn't get
         * re-inserted as a duplicate row, because DomainWiringDemo's exerciseRepository
         * and this repository share the same scoped TractusDbContext (both are
         * AddScoped, resolved from the same scope) — the exercises are already tracked
         * as Unchanged from when they were fetched, and EF Core respects that. */
        context.Sessions.Add(session);
        context.SaveChanges();
    }

    public int Count() => context.Sessions.Count();

    // SOLUTION (phase-05 Challenge 5, stretch): removing the Session is enough — the
    // cascade-delete rule configured in TractusDbContext removes its SessionEntry rows
    // too, at the database level, without this method touching them at all.
    public void DeleteById(Guid sessionId)
    {
        var session = context.Sessions.Single(s => s.Id == sessionId);
        context.Sessions.Remove(session);
        context.SaveChanges();
    }

    // SOLUTION (phase-05 Challenge 5, stretch): queries SessionEntries directly via the
    // shadow "SessionId" property (EF.Property<T> is how you query a shadow property in
    // LINQ, since there's no C# property to write `entry.SessionId` against).
    public int CountEntriesForSession(Guid sessionId) =>
        context.SessionEntries.Count(entry => EF.Property<Guid>(entry, "SessionId") == sessionId);
}
