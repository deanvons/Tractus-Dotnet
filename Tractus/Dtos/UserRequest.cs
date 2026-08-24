using System.ComponentModel.DataAnnotations;

namespace Tractus.Dtos;

/// <summary>The data needed to register a new user.</summary>
/// <param name="Username">Must be unique — see <see cref="Tractus.Services.UserService.AddAsync"/>.</param>
/// <param name="Email">Must be unique — see <see cref="Tractus.Services.UserService.AddAsync"/>.</param>
public record UserRequest(
    [Required, MaxLength(100)] string Username,
    [Required, MaxLength(255), EmailAddress] string Email
);
