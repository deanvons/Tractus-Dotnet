using System.ComponentModel.DataAnnotations;

namespace Tractus.Dtos;

/// <summary>The new display name for a training profile.</summary>
/// <param name="NewDisplayName">The name to change to.</param>
public record UpdateDisplayNameRequest([Required, MaxLength(100)] string NewDisplayName);
