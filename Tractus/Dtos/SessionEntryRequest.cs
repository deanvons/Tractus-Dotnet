using System.ComponentModel.DataAnnotations;
using Tractus.Domain;

namespace Tractus.Dtos;

// Inbound shape for POST /Session/{id}/entries. [Required] on a Guid checks it's not
// Guid.Empty — meaningful here, since an entry with no exercise reference is invalid.
// NOTE: attributes on the constructor parameters, not [property: ...] — see
// ExerciseRequest.cs for why.
public record SessionEntryRequest(
    [Required] Guid ExerciseId,
    Mode Mode,
    Laterality Laterality,
    [Range(0, int.MaxValue)] int Sets,
    [Range(0, int.MaxValue)] int Reps,
    [Range(0, double.MaxValue)] double Resistance,
    string ResistanceUnit,
    double DistanceM,
    double TimeMin
);
