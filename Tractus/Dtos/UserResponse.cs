namespace Tractus.Dtos;

/// <summary>A user, as returned by the API.</summary>
public record UserResponse(Guid Id, string Username, string Email);
