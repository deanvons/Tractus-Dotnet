using Mapster;
using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

// ToResponse() is plain Mapster — TotalSessions matches TrainingWeek.TotalSessions by
// exact name, not flattening, so the UserProfileResponse.Username trap doesn't apply
// here. ToEntity() stays hand-written, same reasoning as every other model's.
public static class TrainingWeekMappingExtensions
{
    public static TrainingWeekResponse ToResponse(this TrainingWeek week) => week.Adapt<TrainingWeekResponse>();

    public static TrainingWeek ToEntity(this TrainingWeekRequest request) =>
        new(Guid.NewGuid(), request.WeekNumber, request.StartDate);
}
