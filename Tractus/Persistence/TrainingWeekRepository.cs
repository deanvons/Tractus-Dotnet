using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

public class TrainingWeekRepository : EfRepository<TrainingWeek>, ITrainingWeekRepository
{
    public TrainingWeekRepository(TractusDbContext context) : base(context)
    {
    }

    /* SOLUTION (phase-11 Challenge 5): ThenInclude(Entries).ThenInclude(Exercise) added
     * so GET /TrainingWeek/{id}/sessions can reuse SessionResponse — without this,
     * session.Entries would come back empty for every session (not loaded, not an
     * error), and ExerciseName needs Exercise loaded to flatten. Same
     * .Include().ThenInclude() chain SessionRepository.GetAllAsync() already uses. */
    public async Task<TrainingWeek?> GetByIdWithSessionsAsync(Guid id) =>
        await Context.TrainingWeeks
            .Include(week => week.Sessions).ThenInclude(session => session.Entries).ThenInclude(entry => entry.Exercise)
            .SingleOrDefaultAsync(week => week.Id == id);

    /* NOTE (phase-11): the genuinely new technique in this branch. week.AddSession(session)
     * updates the in-memory domain object for consistency, but persisting the
     * relationship needs a different move than phase-07's AddEntryToSessionAsync() used
     * — there, a brand-new SessionEntry got its shadow SessionId set automatically via
     * relationship fixup, because it was a NEW entity being added to a tracked
     * collection. Here, `session` already exists as a row; we're changing which week an
     * EXISTING session points at. Context.Entry(session).Property("TrainingWeekId")
     * .CurrentValue sets the shadow foreign key directly through the change tracker —
     * the direct way to write a shadow property when there's no navigation-based path
     * to set it through declaratively. */
    public async Task AssignSessionAsync(TrainingWeek week, Session session)
    {
        week.AddSession(session);
        Context.Entry(session).Property("TrainingWeekId").CurrentValue = week.Id;
        await Context.SaveChangesAsync();
    }
}
