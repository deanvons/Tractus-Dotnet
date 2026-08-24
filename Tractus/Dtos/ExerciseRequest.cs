using System.ComponentModel.DataAnnotations;
using Tractus.Domain;

namespace Tractus.Dtos;

/* Inbound shape for POST /Exercise — not the entity. If Exercise ever gains a field the
 * API shouldn't expose for creation (an audit timestamp, say), it can be added there
 * without this record changing at all — that decoupling is the entire point of having a
 * request DTO instead of binding straight to the entity.
 *
 * NOTE: attributes go directly on the positional constructor parameters, not
 * [property: ...]-targeted. ASP.NET Core's record validation support reads validation
 * metadata from the constructor parameter specifically — targeting the generated
 * property instead produces a runtime warning ("validation metadata... will be ignored")
 * and the constraint silently stops being enforced. */
public record ExerciseRequest(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(100)] string Category,
    [Required, MaxLength(100)] string MovementPattern,
    [Required, MaxLength(100)] string PrimaryMuscle,
    MovementPredictability MovementPredictability
);
