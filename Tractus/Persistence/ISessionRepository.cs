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

    /* NOTE (phase-08): persists a change already made to an already-tracked
     * SessionEntry's own properties (SessionService.MarkEntryDoneAsync() sets
     * entry.Done before calling this). Unlike AddEntryAsync(), there's no Added/Modified
     * ambiguity to resolve here — entry is already tracked as Unchanged (it came from
     * GetAllAsync()'s eager-loaded query), so EF Core's automatic change detection
     * picks up the property mutation correctly on its own the moment SaveChangesAsync()
     * runs. No explicit Update() call needed — that's only for entities the context
     * doesn't already know about. */
    Task UpdateEntryAsync(SessionEntry entry);

    // NOTE (phase-13): backs SessionService.CreateForUserAsync() — combines Add() with a
    // direct shadow-property write, same technique TrainingWeekRepository.AssignSessionAsync
    // uses, except here the session is brand new rather than already persisted.
    Task AddForUserProfileAsync(Session session, Guid userProfileId);

    // NOTE (phase-13): backs SessionService.FindAllForUserAsync() — the owner-scoped
    // replacement for GetAll() on GET /Session. Queries the shadow "UserProfileId" FK
    // directly via EF.Property<T>, same pattern CountEntriesForSessionAsync already uses.
    Task<IReadOnlyList<Session>> FindByUserProfileIdAsync(Guid userProfileId);
}
