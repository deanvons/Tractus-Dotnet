using Tractus.Domain;

namespace Tractus.Persistence;

// Shared CRUD comes from IRepository<User>. FindByUsernameAsync/FindByEmailAsync back
// UserService's uniqueness check — see review-flags.md for why that check is the only
// enforcement in this branch, not a friendlier layer in front of a real DB constraint.
public interface IUserRepository : IRepository<User>
{
    Task<User?> FindByUsernameAsync(string username);
    Task<User?> FindByEmailAsync(string email);
}
