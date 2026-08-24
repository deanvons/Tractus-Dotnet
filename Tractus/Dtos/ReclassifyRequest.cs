using System.ComponentModel.DataAnnotations;

namespace Tractus.Dtos;

// SOLUTION (phase-08 Challenge 3): inbound shape for PATCH /Exercise/{id}/category.
// Attribute on the constructor parameter, not [property: ...] — see ExerciseRequest.cs.
public record ReclassifyRequest([Required, MaxLength(100)] string NewCategory);
