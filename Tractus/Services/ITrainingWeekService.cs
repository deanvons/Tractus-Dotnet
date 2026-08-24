using Tractus.Domain;

namespace Tractus.Services;

public interface ITrainingWeekService
{
    Task<TrainingWeek?> GetByIdAsync(Guid id);
    Task AddAsync(TrainingWeek week);
    Task AssignSessionAsync(Guid weekId, Guid sessionId);
}
