namespace Tractus.Dtos;

/// <summary>A programmed training week, as returned by the API.</summary>
public record TrainingWeekResponse(Guid Id, int WeekNumber, DateOnly StartDate, int TotalSessions);
