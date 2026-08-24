using System.ComponentModel.DataAnnotations;
using Tractus.Domain;

namespace Tractus.Dtos;

// Inbound shape for POST /Session/{id}/entries. [Required] on a Guid checks it's not
// Guid.Empty — meaningful here, since an entry with no exercise reference is invalid.
// NOTE: attributes on the constructor parameters, not [property: ...] — see
// ExerciseRequest.cs for why.
/// <summary>The data needed to add a new entry to an existing session.</summary>
/// <param name="ExerciseId">The exercise being performed. Must reference an existing exercise.</param>
/// <param name="Mode">The prescription type — which measurement fields are meaningful.</param>
/// <param name="Laterality">Which side the movement is performed on.</param>
/// <param name="Sets">Number of sets prescribed.</param>
/// <param name="Reps">Number of reps prescribed.</param>
/// <param name="Resistance">The numeric load value.</param>
/// <param name="ResistanceUnit">The unit Resistance is measured in, e.g. "kg".</param>
/// <param name="DistanceM">Distance, in meters, for distance-based prescriptions.</param>
/// <param name="TimeMin">Time, in minutes, for time-based prescriptions.</param>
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
