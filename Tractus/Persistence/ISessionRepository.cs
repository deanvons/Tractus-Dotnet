using Tractus.Domain;

namespace Tractus.Persistence;

/* The data-access contract for Session. Shared CRUD comes from IRepository<Session>.
 * GetAllAsync is still declared by the base interface, not repeated here — SessionRepository
 * overrides its *implementation* to add eager loading, but the contract callers depend
 * on doesn't change. */
public interface ISessionRepository : IRepository<Session>
{
    Task<int> CountAsync();
    Task<int> CountEntriesForSessionAsync(Guid sessionId);

    /* NOTE (phase-07): persists a new SessionEntry already wired into a tracked
     * Session's Entries collection via Session.AddEntry(). See SessionRepository for
     * why this can't just be "call Update(session) and let EF Core figure it out." */
    Task AddEntryAsync(SessionEntry entry);

    // SOLUTION (phase-07 Challenge 3): the inverse of AddEntryAsync().
    Task RemoveEntryAsync(SessionEntry entry);
}
