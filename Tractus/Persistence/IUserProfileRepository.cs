using Tractus.Domain;

namespace Tractus.Persistence;

/* Shared CRUD comes from IRepository<UserProfile>. GetByIdWithUserAsync exists
 * separately, not as an override of the inherited GetByIdAsync — phase-06's README
 * calls GetAllAsync's `virtual` "the one deliberate seam" in EfRepository<T>, and
 * widening that claim just for this one method isn't worth it when a plainly-named new
 * method does the same job without touching the generic base at all. */
public interface IUserProfileRepository : IRepository<UserProfile>
{
    Task<UserProfile?> GetByIdWithUserAsync(Guid id);

    // SOLUTION (phase-11 Challenge 3): resolves a profile starting from the owning
    // User's id, not the profile's own id — DELETE /User/{userId}/profile only has the
    // user's id to work with, matching the nested-ownership route it lives under.
    Task<UserProfile?> GetByUserIdAsync(Guid userId);
}
