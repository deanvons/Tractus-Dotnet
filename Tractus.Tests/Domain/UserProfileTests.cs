using Tractus.Domain;

namespace Tractus.Tests.Domain;

public class UserProfileTests
{
    private static User SampleUser() => new(Guid.NewGuid(), "dean", "dean@example.com", sub: null);

    [Fact]
    public void AddSession_AppendsToSessions()
    {
        var profile = new UserProfile(Guid.NewGuid(), SampleUser(), "Dean");
        var session = new Session(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today));

        profile.AddSession(session);

        Assert.Single(profile.Sessions);
        Assert.Equal(session, profile.Sessions[0]);
    }

    [Fact]
    public void DisplayName_CanBeUpdatedAfterConstruction()
    {
        var profile = new UserProfile(Guid.NewGuid(), SampleUser(), "Dean");

        profile.DisplayName = "Deano";

        Assert.Equal("Deano", profile.DisplayName);
    }

    [Fact]
    public void User_IsSetFromConstructorAndDoesNotChange()
    {
        var user = SampleUser();
        var profile = new UserProfile(Guid.NewGuid(), user, "Dean");

        Assert.Equal(user, profile.User);
    }
}
