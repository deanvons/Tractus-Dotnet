using System.ComponentModel.DataAnnotations;

namespace Tractus.Dtos;

/// <summary>The data needed to start a new programmed training week.</summary>
/// <param name="WeekNumber">This week's position in the program. Must be between 1 and 52.</param>
/// <param name="StartDate">The date the week begins.</param>
public record TrainingWeekRequest(
    [Range(1, 52)] int WeekNumber,
    DateOnly StartDate
);
