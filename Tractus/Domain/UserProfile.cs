using System.ComponentModel.DataAnnotations;

namespace Tractus.Domain;

/* Represents the training profile of a Tractus user.
 *
 * UserProfile has a one-to-one relationship with User. Where User holds identity (who
 * you are), UserProfile holds training context (how you train). Sessions belong to a
 * profile — not directly to a user — because the profile is the training entity. This
 * distinction matters once injury-management flags and training preferences are
 * introduced: those settings belong here, not on User.
 *
 * Future fields on this class (not added here because the feature that needs them
 * hasn't been introduced yet): trunk-load tracking, SI-joint management flags, injury
 * flags.
 *
 * NOTE (phase-10): now a real EF Core entity. Its relationship to User is required (a
 * profile without a user makes no sense); its relationship to Session is optional, same
 * reasoning as TrainingWeek's — see TractusDbContext.OnModelCreating() and the phase-10
 * README. */
public class UserProfile
{
    // Id and User are private-set auto-properties — see the phase-05 README for why
    // phase-01's readonly fields became this shape instead.
    [Key]
    public Guid Id { get; private set; }

    public User User { get; private set; } = null!;

    /* sessions is the backing field EF Core populates directly for the Sessions
     * navigation — same pattern as Session.entries and TrainingWeek.sessions. */
    private readonly List<Session> sessions = new();

    public UserProfile(Guid id, User user, string displayName)
    {
        Id = id;
        User = user;
        DisplayName = displayName;
    }

    // NOTE: EF Core materialization constructor.
    private UserProfile()
    {
    }

    public void AddSession(Session session) => sessions.Add(session);

    // DisplayName is a plain mutable auto-property — an athlete may update it.
    [Required]
    [MaxLength(100)]
    public string DisplayName { get; set; } = null!;

    public IReadOnlyList<Session> Sessions => sessions.AsReadOnly();

    public override string ToString() =>
        $"UserProfile{{DisplayName='{DisplayName}', User={User.Username}, Sessions={sessions.Count}}}";
}
