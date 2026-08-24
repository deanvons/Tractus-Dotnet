namespace Tractus.Dtos;

/// <summary>A user's training profile, as returned by the API.</summary>
public record UserProfileResponse(Guid Id, string DisplayName, Guid UserId, string Username);
