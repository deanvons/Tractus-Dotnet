using Tractus.Domain;

namespace Tractus.Dtos;

/* Outbound shape for a single session entry. SiRisk is the field this port's version of
 * the "why DTOs exist" argument is actually about — SessionService.ComputeSiRisk()
 * derives it at read time; it never exists on SessionEntry and is never written to the
 * database. See the phase-08 README's "Why we made this decision". */
public record SessionEntryResponse(
    Guid Id,
    Guid ExerciseId,
    string ExerciseName,
    Mode Mode,
    Laterality Laterality,
    bool Done,
    int Sets,
    int Reps,
    double Resistance,
    string ResistanceUnit,
    double DistanceM,
    double TimeMin,
    SiRiskLevel SiRisk
);
