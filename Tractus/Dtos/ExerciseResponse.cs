using Tractus.Domain;

namespace Tractus.Dtos;

/* Outbound shape for an exercise. No SiRisk field here — unlike the Java branch, which
 * computes siRisk per-Exercise and exposes it on ExerciseResponse. This port's Laterality
 * has lived on SessionEntry since phase-01, so SiRisk is computed per-entry and exposed
 * on SessionEntryResponse instead. See the phase-07/phase-08 READMEs and review-flags.md. */
/// <summary>An exercise, as returned by the API.</summary>
public record ExerciseResponse(
    Guid Id,
    string Name,
    string Category,
    string MovementPattern,
    string PrimaryMuscle,
    MovementPredictability MovementPredictability
);
