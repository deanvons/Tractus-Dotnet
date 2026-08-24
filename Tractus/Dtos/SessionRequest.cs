namespace Tractus.Dtos;

// Inbound shape for POST /Session. Just a date — entries are added afterward via
// POST /Session/{id}/entries, matching how a session is actually built up in practice
// (see phase-01's Session.cs).
public record SessionRequest(DateOnly Date);
