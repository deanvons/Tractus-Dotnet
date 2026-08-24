using Tractus.Domain;

namespace Tractus.Services;

public interface ISessionService
{
    Task<IReadOnlyList<Session>> GetAllAsync();

    // NOTE (phase-08): added for SessionController's GET /{id} and DELETE /{id}
    // actions. Entries come back eager-loaded — see SessionRepository.GetAllAsync().
    Task<Session?> GetByIdAsync(Guid id);

    Task AddAsync(Session session);
    Task<int> CountAsync();
    void Delete(Session session);
    Task<int> CountEntriesForSessionAsync(Guid sessionId);

    // The cross-entity operation this phase is built around — see SessionService for why
    // no single repository could implement this.
    Task AddEntryToSessionAsync(Guid sessionId, Guid exerciseId, Mode mode, Laterality laterality,
        int sets, int reps, double resistance, string resistanceUnit, double distanceM, double timeMin);

    // SOLUTION (phase-07 Challenge 3): the inverse of AddEntryToSessionAsync().
    Task RemoveEntryFromSessionAsync(Guid sessionId, Guid entryId);

    // NOTE (phase-08): backs PATCH /Session/{sessionId}/entries/{entryId}/done.
    // Returns the updated entry so the controller can map it straight into a response.
    Task<SessionEntry> MarkEntryDoneAsync(Guid sessionId, Guid entryId, bool done);

    // Derived values — never stored, computed fresh every call.
    SiRiskLevel ComputeSiRisk(SessionEntry entry);
    double ComputeSessionTrunkLoad(Session session);

    // SOLUTION (phase-07 Challenge 5, stretch): the full SiRisk picture for a session,
    // not just one entry at a time.
    Task<IReadOnlyDictionary<SiRiskLevel, int>> SummarizeSiRiskAsync(Guid sessionId);
}
