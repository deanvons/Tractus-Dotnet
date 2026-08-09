using Tractus.Domain;

namespace Tractus.Persistence;

/* The data-access contract for Session — deliberately narrower than the domain object
 * itself. This repository only persists a session's Id and Date; SessionEntry stays
 * in-memory. See AdoSessionRepository and the phase-03 README for why. */
public interface ISessionRepository
{
    IReadOnlyList<Session> GetAll();
    void Insert(Session session);

    // SOLUTION (Challenge 5, stretch): count session rows without fetching or mapping any.
    int Count();

    // SOLUTION (phase-05 Challenge 5, stretch): remove a session by id, and a way to
    // confirm the cascade-delete rule removed its entries too.
    void DeleteById(Guid sessionId);
    int CountEntriesForSession(Guid sessionId);
}
