using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

/* The one class in this codebase that knows a foreign key named SessionId or ExerciseId
 * exists at all. Everything relational that Data Annotations can't express cleanly —
 * the Session -> SessionEntry and SessionEntry -> Exercise relationships, the
 * cascade-delete rule, and the shadow foreign keys — is configured here in
 * OnModelCreating instead. See the phase-05 README's "Why we made this decision" for why
 * this split (Data Annotations on Exercise, Fluent API here) is deliberate. */
public class TractusDbContext : DbContext
{
    public TractusDbContext(DbContextOptions<TractusDbContext> options) : base(options)
    {
    }

    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<SessionEntry> SessionEntries => Set<SessionEntry>();
    public DbSet<TrainingWeek> TrainingWeeks => Set<TrainingWeek>();

    // NOTE (phase-10): "Users" — EF Core's default pluralization convention dodges
    // Postgres's reserved `user` keyword by accident, not by an explicit [Table(...)].
    // See the phase-10 README.
    public DbSet<User> Users => Set<User>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        /* Session -> SessionEntry: one-to-many, with a shadow "SessionId" foreign key
         * (no SessionId property exists on SessionEntry itself) and cascade delete —
         * removing a session removes its entries too. Session.Entries has no public
         * setter, so EF Core is pointed at the private `entries` field directly. */
        modelBuilder.Entity<Session>()
            .HasMany(session => session.Entries)
            .WithOne()
            .HasForeignKey("SessionId")
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Session>()
            .Navigation(session => session.Entries)
            .HasField("entries")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        /* SessionEntry -> Exercise: many-to-one, with a shadow "ExerciseId" foreign key.
         * Every entry must reference an exercise — IsRequired() makes that a NOT NULL
         * column, matching the domain rule that a SessionEntry never exists without one.
         * NOTE: EF Core's convention defaults a required relationship to cascade delete
         * — deleting an Exercise would silently delete every SessionEntry that logged
         * it. DeleteBehavior.Restrict overrides that: deleting a still-referenced
         * Exercise throws instead of quietly destroying training history. */
        modelBuilder.Entity<SessionEntry>()
            .HasOne(entry => entry.Exercise)
            .WithMany()
            .HasForeignKey("ExerciseId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        /* NOTE (phase-10): TrainingWeek -> Session: one-to-many, with a shadow
         * "TrainingWeekId" foreign key on Session. Unlike SessionEntry's required
         * relationships above, this one is deliberately optional (no IsRequired()) —
         * every Session row created since phase-02 predates TrainingWeek entirely, and
         * a NOT NULL constraint would break every one of them the moment this migration
         * ran. DeleteBehavior.SetNull matches: deleting a TrainingWeek orphans its
         * sessions instead of destroying real logged training data. */
        modelBuilder.Entity<TrainingWeek>()
            .HasMany(week => week.Sessions)
            .WithOne()
            .HasForeignKey("TrainingWeekId")
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<TrainingWeek>()
            .Navigation(week => week.Sessions)
            .HasField("sessions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        /* NOTE (phase-10): UserProfile -> User: required one-to-one, with a shadow
         * "UserId" foreign key on UserProfile. A profile without a user makes no sense,
         * so this stays required (and defaults to cascade delete — deleting a User
         * deletes its UserProfile too, unlike the optional relationships below). There's
         * no User.Profile navigation property — WithOne() with no argument declares the
         * inverse side exists without requiring a C# property for it, the direct
         * analog of JPA's mappedBy pointing at a side that has no matching field. */
        modelBuilder.Entity<UserProfile>()
            .HasOne(profile => profile.User)
            .WithOne()
            .HasForeignKey<UserProfile>("UserId")
            .IsRequired();

        /* UserProfile -> Session: one-to-many, with a shadow "UserProfileId" foreign
         * key on Session. Same optional/SetNull reasoning as TrainingWeek -> Session
         * above — every existing Session row predates this relationship too. */
        modelBuilder.Entity<UserProfile>()
            .HasMany(profile => profile.Sessions)
            .WithOne()
            .HasForeignKey("UserProfileId")
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<UserProfile>()
            .Navigation(profile => profile.Sessions)
            .HasField("sessions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        /* NOTE (phase-13): a real unique index, unlike Username/Email above (see
         * review-flags.md's phase-11 entry for why those two still have none). Postgres
         * allows any number of rows where Sub is NULL under a unique index — NULLs are
         * never considered equal to each other — so users created manually via
         * POST /User, who have no Keycloak identity yet, don't collide with one another
         * or block a future login from claiming a Sub. */
        modelBuilder.Entity<User>()
            .HasIndex(user => user.Sub)
            .IsUnique();
    }
}
