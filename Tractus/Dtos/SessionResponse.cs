namespace Tractus.Dtos;

/// <summary>A training session, with its entries, as returned by the API.</summary>
public record SessionResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<SessionEntryResponse> Entries
);
