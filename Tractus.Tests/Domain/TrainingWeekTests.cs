using Tractus.Domain;

namespace Tractus.Tests.Domain;

public class TrainingWeekTests
{
    [Fact]
    public void AddSession_AppendsToSessions()
    {
        var week = new TrainingWeek(Guid.NewGuid(), weekNumber: 1, DateOnly.FromDateTime(DateTime.Today));
        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));

        week.AddSession(session);

        Assert.Single(week.Sessions);
        Assert.Equal(session, week.Sessions[0]);
    }

    [Fact]
    public void Constructor_SetsWeekNumberAndStartDate()
    {
        var startDate = DateOnly.FromDateTime(DateTime.Today);

        var week = new TrainingWeek(Guid.NewGuid(), weekNumber: 3, startDate);

        Assert.Equal(3, week.WeekNumber);
        Assert.Equal(startDate, week.StartDate);
    }
}
