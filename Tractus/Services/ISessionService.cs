using Tractus.Domain;

namespace Tractus.Services;

public interface ISessionService
{
    Task<IReadOnlyList<Session>> GetAllAsync();

    // NOTE (phase-13): the owner-scoped replacement GET /Session actually calls now —
    // GetAllAsync() above stays on the interface but is no longer reachable from any
    // controller action; every real caller goes through the profile resolved from their
    // own token instead.
    Task<IReadOnlyList<Session>> FindAllForUserAsync(string sub);

    // NOTE (phase-08): added for SessionController's GET /{id} and DELETE /{id}
    // actions. Entries come back eager-loaded — see SessionRepository.GetAllAsync().
    Task<Session?> GetByIdAsync(Guid id);

    Task AddAsync(Session session);

    // NOTE (phase-13): the owner-scoped replacement POST /Session actually calls now —
    // sets the owning profile from the caller's own token, never from the request body.
    Task<Session> CreateForUserAsync(Session session, string sub);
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
