using Mapster;
using Tractus.Domain;
using Tractus.Dtos;

namespace Tractus.Mapping;

/* Compare this file to the previous commit. ToResponse() is now one line —
 * Exercise.Adapt<ExerciseResponse>() — because every field on ExerciseResponse matches
 * a property on Exercise by name; Mapster's convention-based codegen handles the rest
 * with no configuration at all.
 *
 * ToEntity() stays hand-written. Mapster can't derive Guid.NewGuid() from field names
 * alone — the same reason the Java branch's MapStruct mapper keeps toEntity as a
 * hand-written default method instead of generating it. Not every mapping direction
 * automates away; this is what's genuinely left over once it does. */
public static class ExerciseMappingExtensions
{
    public static ExerciseResponse ToResponse(this Exercise exercise) =>
        exercise.Adapt<ExerciseResponse>();

    public static Exercise ToEntity(this ExerciseRequest request) =>
        new(Guid.NewGuid(), request.Name, request.Category, request.MovementPattern,
            request.PrimaryMuscle, request.MovementPredictability);

    // NOTE (phase-14): backs PUT /Exercise/{id} — preserves the existing id instead of
    // generating a new one, so IExerciseRepository.Update() replaces the right row.
    public static Exercise ToEntity(this ExerciseRequest request, Guid id) =>
        new(id, request.Name, request.Category, request.MovementPattern,
            request.PrimaryMuscle, request.MovementPredictability);
}
