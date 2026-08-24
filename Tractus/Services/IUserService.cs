using Tractus.Domain;

namespace Tractus.Services;

public interface IUserService
{
    Task<User?> GetByIdAsync(Guid id);
    Task AddAsync(User user);
}
