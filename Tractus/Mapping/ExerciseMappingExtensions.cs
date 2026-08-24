using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

/* Hand-rolled field-by-field mapping — every line here is boilerplate with no logic,
 * which is exactly what the next commit replaces with Mapster. Keep this commit in git
 * history: it's what .Adapt<T>() is doing on your behalf, in the amount of code it would
 * take to write by hand. */
public static class ExerciseMappingExtensions
{
    public static ExerciseResponse ToResponse(this Exercise exercise) =>
        new(exercise.Id, exercise.Name, exercise.Category, exercise.MovementPattern,
            exercise.PrimaryMuscle, exercise.MovementPredictability);

    public static Exercise ToEntity(this ExerciseRequest request) =>
        new(Guid.NewGuid(), request.Name, request.Category, request.MovementPattern,
            request.PrimaryMuscle, request.MovementPredictability);
}
