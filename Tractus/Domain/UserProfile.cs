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
 * flags. */
public class UserProfile
{
    // Id and User are readonly — the identity of a profile and who it belongs to never
    // change after creation.
    private readonly Guid id;
    private readonly User user;

    /* Sessions is readonly — the list reference never changes — but sessions are added
     * via AddSession(). Exposing it as IReadOnlyList<Session> through the Sessions
     * property prevents external mutation, same pattern as Session.Entries above. */
    private readonly List<Session> sessions;

    public UserProfile(Guid id, User user, string displayName)
    {
        this.id = id;
        this.user = user;
        DisplayName = displayName;
        sessions = new List<Session>();
    }

    public void AddSession(Session session) => sessions.Add(session);

    public Guid Id => id;
    public User User => user;

    // DisplayName is a plain mutable auto-property — an athlete may update it.
    public string DisplayName { get; set; }

    public IReadOnlyList<Session> Sessions => sessions.AsReadOnly();

    public override string ToString() =>
        $"UserProfile{{DisplayName='{DisplayName}', User={user.Username}, Sessions={sessions.Count}}}";
}
