namespace Tractus.Dtos;

public record SessionResponse(
    Guid Id,
    DateOnly Date,
    IReadOnlyList<SessionEntryResponse> Entries
);
