namespace Tractus.Dtos;

/// <summary>
/// The authenticated user together with their training profile. Returned by
/// <c>GET /User/me</c> — unlike <see cref="UserResponse"/>, the profile is always
/// present, because that endpoint provisions one if it doesn't exist yet.
/// </summary>
public record UserWithProfileResponse(Guid Id, string Username, string Email, UserProfileResponse Profile);
