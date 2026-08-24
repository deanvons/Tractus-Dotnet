using Tractus.Domain;

namespace Tractus.Persistence;

public interface ITrainingWeekRepository : IRepository<TrainingWeek>
{
    // Same reasoning as UserProfileRepository.GetByIdWithUserAsync — the inherited
    // GetByIdAsync() doesn't eager-load Sessions, and TrainingWeekResponse's
    // TotalSessions needs it loaded to be accurate rather than always reading 0.
    Task<TrainingWeek?> GetByIdWithSessionsAsync(Guid id);

    /* The technique this branch's README calls out as genuinely new: Session has no
     * navigation property pointing back at TrainingWeek, only the reverse — so there's
     * no domain-level way to say "this session now belongs to this week" the way
     * AddEntryToSessionAsync() could just construct a new SessionEntry referencing its
     * Exercise. This sets the shadow TrainingWeekId foreign key directly. */
    Task AssignSessionAsync(TrainingWeek week, Session session);
}
