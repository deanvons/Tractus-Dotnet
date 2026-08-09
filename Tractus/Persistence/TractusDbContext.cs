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
    }
}
