using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

/* Compare this to EfSessionRepository from phase-05. GetByIdAsync and AddAsync are
 * inherited unchanged. GetAllAsync is overridden — the one entity in this codebase where
 * the generic base's default (no eager loading) isn't good enough. */
public class SessionRepository : EfRepository<Session>, ISessionRepository
{
    public SessionRepository(TractusDbContext context) : base(context)
    {
    }

    /* override, not a new method — callers depending on IRepository<Session> (or
     * ISessionRepository) get this version automatically, with no idea it's not the
     * generic base's implementation. .Include(s => s.Entries).ThenInclude(e => e.Exercise)
     * is eager loading — without it, every Session here would come back with an empty
     * Entries list, silently, no exception. See the phase-05 README's "What this phase
     * revealed" for why that's a sharper foot-gun than it sounds. */
    public override async Task<IReadOnlyList<Session>> GetAllAsync() =>
        await Context.Sessions
            .Include(session => session.Entries)
            .ThenInclude(entry => entry.Exercise)
            .ToListAsync();

    public async Task<int> CountAsync() => await Context.Sessions.CountAsync();

    // Queries SessionEntries directly via the shadow "SessionId" property —
    // EF.Property<T> is how you query a shadow property in LINQ, since there's no C#
    // property to write `entry.SessionId` against.
    public async Task<int> CountEntriesForSessionAsync(Guid sessionId) =>
        await Context.SessionEntries.CountAsync(entry => EF.Property<Guid>(entry, "SessionId") == sessionId);

    /* NOTE (phase-07): a genuine bug, caught while building this method, not a
     * hypothetical. SessionService.AddEntryToSessionAsync() calls Session.AddEntry(entry)
     * to wire a new SessionEntry into an already-tracked Session's Entries collection,
     * then needs to persist it. The first attempt called the inherited Update(session) —
     * that produced a DbUpdateConcurrencyException ("expected to affect 1 row, affected
     * 0"), because Update() walks the whole reachable graph, finds `entry` untracked
     * with an already-populated (client-generated) Guid key, and — with no way to tell
     * a fresh client-generated key apart from one that already exists in the
     * database — marks it Modified instead of Added, generating an UPDATE for a row
     * that was never inserted. Explicitly adding the entry to its own DbSet here avoids
     * the ambiguity entirely: EF Core tracks it as Added unambiguously, then relationship
     * fixup (Session already has this entry in its tracked Entries collection) sets the
     * shadow SessionId foreign key correctly on save. */
    public async Task AddEntryAsync(SessionEntry entry)
    {
        Context.SessionEntries.Add(entry);
        await Context.SaveChangesAsync();
    }

    // SOLUTION (phase-07 Challenge 3): the inverse of AddEntryAsync() — same directness,
    // no ambiguity about Added/Modified/Deleted state to worry about here since Remove()
    // is unambiguous regardless of how the key was generated.
    public async Task RemoveEntryAsync(SessionEntry entry)
    {
        Context.SessionEntries.Remove(entry);
        await Context.SaveChangesAsync();
    }

    // NOTE (phase-08): entry is already tracked; SaveChangesAsync() alone is enough to
    // persist whatever property the caller already changed on it.
    public async Task UpdateEntryAsync(SessionEntry entry) => await Context.SaveChangesAsync();

    /* NOTE (phase-13): the same "Add unambiguously, then stamp the shadow FK directly"
     * technique AddEntryAsync() above already established, except here the shadow
     * property is set BEFORE SaveChangesAsync() runs, on a brand-new entity, rather than
     * after — session doesn't exist in the database yet, so there's no separate
     * "assign an existing row" step the way TrainingWeekRepository.AssignSessionAsync
     * needed for an already-persisted Session. */
    public async Task AddForUserProfileAsync(Session session, Guid userProfileId)
    {
        await Context.Sessions.AddAsync(session);
        Context.Entry(session).Property("UserProfileId").CurrentValue = userProfileId;
        await Context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Session>> FindByUserProfileIdAsync(Guid userProfileId) =>
        await Context.Sessions
            .Include(session => session.Entries)
            .ThenInclude(entry => entry.Exercise)
            .Where(session => EF.Property<Guid?>(session, "UserProfileId") == userProfileId)
            .ToListAsync();
}
