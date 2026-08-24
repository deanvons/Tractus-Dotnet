using Tractus.Domain;

namespace Tractus.Services;

public interface ISessionService
{
    Task<IReadOnlyList<Session>> GetAllAsync();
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

    // Derived values — never stored, computed fresh every call.
    SiRiskLevel ComputeSiRisk(SessionEntry entry);
    double ComputeSessionTrunkLoad(Session session);

    // SOLUTION (phase-07 Challenge 5, stretch): the full SiRisk picture for a session,
    // not just one entry at a time.
    Task<IReadOnlyDictionary<SiRiskLevel, int>> SummarizeSiRiskAsync(Guid sessionId);
}
