using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus.Services;

/* Depends on BOTH ISessionRepository and IExerciseRepository — the concrete reason is
 * AddEntryToSessionAsync(), which genuinely needs both entities. ExerciseService never
 * needs to know Session exists; SessionService can't avoid knowing Exercise exists,
 * because the operation it's responsible for spans both. */
public class SessionService : ISessionService
{
    private readonly ISessionRepository sessionRepository;
    private readonly IExerciseRepository exerciseRepository;

    public SessionService(ISessionRepository sessionRepository, IExerciseRepository exerciseRepository)
    {
        this.sessionRepository = sessionRepository;
        this.exerciseRepository = exerciseRepository;
    }

    public Task<IReadOnlyList<Session>> GetAllAsync() => sessionRepository.GetAllAsync();

    /* NOTE (phase-08): the inherited IRepository<Session>.GetByIdAsync() (via
     * EfRepository<T>.GetByIdAsync()) uses FindAsync(), which does NOT eager-load
     * Entries — only the overridden GetAllAsync() does. Rather than duplicate the
     * .Include() chain in a second repository method, this reuses GetAllAsync() and
     * filters — the same pattern RemoveEntryFromSessionAsync() and
     * SummarizeSiRiskAsync() already use below. Less efficient than a dedicated query;
     * simple and consistent, and this repo has never optimized for scale. */
    public async Task<Session?> GetByIdAsync(Guid id) =>
        (await sessionRepository.GetAllAsync()).SingleOrDefault(s => s.Id == id);

    public Task AddAsync(Session session) => sessionRepository.AddAsync(session);

    public Task<int> CountAsync() => sessionRepository.CountAsync();

    public void Delete(Session session) => sessionRepository.Delete(session);

    public Task<int> CountEntriesForSessionAsync(Guid sessionId) =>
        sessionRepository.CountEntriesForSessionAsync(sessionId);

    /* The cross-entity operation no single repository could implement: load the session,
     * load the exercise, build a SessionEntry referencing both, attach it, save. This is
     * exactly the kind of coordination a service layer exists for. */
    public async Task AddEntryToSessionAsync(Guid sessionId, Guid exerciseId, Mode mode, Laterality laterality,
        int sets, int reps, double resistance, string resistanceUnit, double distanceM, double timeMin)
    {
        var session = await sessionRepository.GetByIdAsync(sessionId);
        if (session is null)
        {
            throw new InvalidOperationException($"No session found with id {sessionId}.");
        }

        var exercise = await exerciseRepository.GetByIdAsync(exerciseId);
        if (exercise is null)
        {
            throw new InvalidOperationException($"No exercise found with id {exerciseId}.");
        }

        var entry = new SessionEntry(Guid.NewGuid(), exercise, mode, laterality,
            done: false, sets, reps, resistance, resistanceUnit, distanceM, timeMin);

        /* NOTE: session.AddEntry() wires the new entry into the domain object; the
         * repository's AddEntryAsync() is what actually persists it — not Update(session).
         * See SessionRepository.AddEntryAsync() for why Update() is the wrong tool here;
         * this was a genuine bug caught while building this method, not a hypothetical. */
        session.AddEntry(entry);
        await sessionRepository.AddEntryAsync(entry);
    }

    /* SOLUTION (phase-07 Challenge 3): the inverse operation. Loads every session
     * (GetAllAsync() eager-loads Entries — see SessionRepository), finds the one being
     * asked for and the specific entry within it, removes the entry from the domain
     * object via Session.RemoveEntry(), then persists via the repository's
     * RemoveEntryAsync(). Both lookups throw on a miss rather than silently no-op-ing —
     * same "loud, not silent" reasoning as AddEntryToSessionAsync's checks. */
    public async Task RemoveEntryFromSessionAsync(Guid sessionId, Guid entryId)
    {
        var sessions = await sessionRepository.GetAllAsync();
        var session = sessions.SingleOrDefault(s => s.Id == sessionId);
        if (session is null)
        {
            throw new InvalidOperationException($"No session found with id {sessionId}.");
        }

        var entry = session.Entries.SingleOrDefault(e => e.Id == entryId);
        if (entry is null)
        {
            throw new InvalidOperationException($"No entry with id {entryId} found in session {sessionId}.");
        }

        session.RemoveEntry(entry);
        await sessionRepository.RemoveEntryAsync(entry);
    }

    /* NOTE (phase-08): backs the PATCH endpoint. Same lookup pattern as
     * RemoveEntryFromSessionAsync() — find the session, find the entry within it — then
     * mutate the one field this operation is actually about (Done already has a public
     * setter; it's been legitimately mutable since phase-01) and persist via
     * UpdateEntryAsync(), which is just SaveChangesAsync() under the hood since entry
     * is already tracked. */
    public async Task<SessionEntry> MarkEntryDoneAsync(Guid sessionId, Guid entryId, bool done)
    {
        var sessions = await sessionRepository.GetAllAsync();
        var session = sessions.SingleOrDefault(s => s.Id == sessionId);
        if (session is null)
        {
            throw new InvalidOperationException($"No session found with id {sessionId}.");
        }

        var entry = session.Entries.SingleOrDefault(e => e.Id == entryId);
        if (entry is null)
        {
            throw new InvalidOperationException($"No entry with id {entryId} found in session {sessionId}.");
        }

        entry.Done = done;
        await sessionRepository.UpdateEntryAsync(entry);

        return entry;
    }

    /* Pure function — no repository call at all. Derives a risk level from data already
     * in hand: an entry's own Laterality, and its Exercise's MovementPredictability.
     * Mirrors the Java branch's ExerciseService.computeSiRisk(), adapted to where this
     * port's Laterality actually lives — see the phase-07 README and review-flags.md. */
    public SiRiskLevel ComputeSiRisk(SessionEntry entry)
    {
        if (entry.Exercise.MovementPredictability == MovementPredictability.Unpredictable)
        {
            return SiRiskLevel.High;
        }

        return entry.Laterality switch
        {
            Laterality.Bilateral => entry.Exercise.MovementPredictability == MovementPredictability.Dynamic
                ? SiRiskLevel.LowMedium
                : SiRiskLevel.Low,
            Laterality.Left or Laterality.Right => entry.Exercise.MovementPredictability == MovementPredictability.Dynamic
                ? SiRiskLevel.MediumHigh
                : SiRiskLevel.Medium,
            _ => SiRiskLevel.Low,
        };
    }

    /* Also a pure function — sums Resistance across every entry in the session whose
     * Exercise.Category is "Anti-Rotation / SI". Mirrors the Java branch's
     * sessionTrunkLoad derivation: the load a session places specifically on
     * trunk/anti-rotation capacity, distinct from total volume. */
    public double ComputeSessionTrunkLoad(Session session) =>
        session.Entries
            .Where(entry => entry.Exercise.Category == "Anti-Rotation / SI")
            .Sum(entry => entry.Resistance);

    // SOLUTION (phase-07 Challenge 5, stretch): a count of entries at each SiRisk level
    // for one session — built on top of ComputeSiRisk(), not a separate calculation.
    public async Task<IReadOnlyDictionary<SiRiskLevel, int>> SummarizeSiRiskAsync(Guid sessionId)
    {
        var sessions = await sessionRepository.GetAllAsync();
        var session = sessions.SingleOrDefault(s => s.Id == sessionId);
        if (session is null)
        {
            throw new InvalidOperationException($"No session found with id {sessionId}.");
        }

        return session.Entries
            .Select(ComputeSiRisk)
            .GroupBy(level => level)
            .ToDictionary(group => group.Key, group => group.Count());
    }
}
