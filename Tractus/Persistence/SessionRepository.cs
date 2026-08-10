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
}
