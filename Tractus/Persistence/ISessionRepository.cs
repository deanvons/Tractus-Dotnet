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
}
