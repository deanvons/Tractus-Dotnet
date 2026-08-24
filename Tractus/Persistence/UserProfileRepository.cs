using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

public class UserProfileRepository : EfRepository<UserProfile>, IUserProfileRepository
{
    public UserProfileRepository(TractusDbContext context) : base(context)
    {
    }

    // The inherited GetByIdAsync() (via FindAsync()) doesn't eager-load User — same
    // "not loaded unless you ask" behavior phase-05's README warned about for Session.
    // UserProfileResponse needs the owning User's Username, so this Include()s it
    // explicitly rather than risk a null reference at the mapping step.
    public async Task<UserProfile?> GetByIdWithUserAsync(Guid id) =>
        await Context.UserProfiles.Include(profile => profile.User).SingleOrDefaultAsync(profile => profile.Id == id);

    // SOLUTION (phase-11 Challenge 3): filters through the User navigation rather than
    // reading the shadow "UserId" FK via EF.Property<T>() — UserProfile.User is a real,
    // required navigation property, so a normal LINQ predicate on profile.User.Id reaches
    // the same shadow column without needing the lower-level EF.Property<T> syntax.
    public async Task<UserProfile?> GetByUserIdAsync(Guid userId) =>
        await Context.UserProfiles.SingleOrDefaultAsync(profile => profile.User.Id == userId);
}
