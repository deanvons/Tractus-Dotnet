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
}
