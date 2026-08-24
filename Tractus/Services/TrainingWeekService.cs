using Tractus.Domain;
using Tractus.Persistence;

namespace Tractus.Services;

// Depends on both ITrainingWeekRepository and ISessionRepository — the concrete reason
// is AssignSessionAsync(), the same shape as every other cross-entity operation in this
// repo since SessionService.AddEntryToSessionAsync() in phase-07.
public class TrainingWeekService : ITrainingWeekService
{
    private readonly ITrainingWeekRepository trainingWeekRepository;
    private readonly ISessionRepository sessionRepository;

    public TrainingWeekService(ITrainingWeekRepository trainingWeekRepository, ISessionRepository sessionRepository)
    {
        this.trainingWeekRepository = trainingWeekRepository;
        this.sessionRepository = sessionRepository;
    }

    public Task<TrainingWeek?> GetByIdAsync(Guid id) => trainingWeekRepository.GetByIdWithSessionsAsync(id);

    public Task AddAsync(TrainingWeek week) => trainingWeekRepository.AddAsync(week);

    public async Task AssignSessionAsync(Guid weekId, Guid sessionId)
    {
        var week = await trainingWeekRepository.GetByIdWithSessionsAsync(weekId);
        if (week is null)
        {
            throw new InvalidOperationException($"No training week found with id {weekId}.");
        }

        var session = await sessionRepository.GetByIdAsync(sessionId);
        if (session is null)
        {
            throw new InvalidOperationException($"No session found with id {sessionId}.");
        }

        await trainingWeekRepository.AssignSessionAsync(week, session);
    }
}
