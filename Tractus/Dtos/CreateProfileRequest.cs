using System.ComponentModel.DataAnnotations;

namespace Tractus.Dtos;

/// <summary>The data needed to create a training profile for an existing user.</summary>
/// <param name="DisplayName">The name shown for this user's training profile.</param>
public record CreateProfileRequest([Required, MaxLength(100)] string DisplayName);
