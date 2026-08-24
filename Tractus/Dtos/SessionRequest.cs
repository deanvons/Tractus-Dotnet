namespace Tractus.Dtos;

// Inbound shape for POST /Session. Just a date — entries are added afterward via
// POST /Session/{id}/entries, matching how a session is actually built up in practice
// (see phase-01's Session.cs).
/// <summary>The data needed to start a new, empty training session.</summary>
/// <param name="Date">The date the session takes place.</param>
public record SessionRequest(DateOnly Date);
