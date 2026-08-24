using Microsoft.EntityFrameworkCore;
using Tractus.Domain;

namespace Tractus.Persistence;

// Nothing overridden from EfRepository<User> — User has no relationships to eagerly
// load, same reason ExerciseRepository needed no override back in phase-06.
public class UserRepository : EfRepository<User>, IUserRepository
{
    public UserRepository(TractusDbContext context) : base(context)
    {
    }

    public async Task<User?> FindByUsernameAsync(string username) =>
        await Context.Users.SingleOrDefaultAsync(u => u.Username == username);

    public async Task<User?> FindByEmailAsync(string email) =>
        await Context.Users.SingleOrDefaultAsync(u => u.Email == email);

    public async Task<User?> FindBySubAsync(string sub) =>
        await Context.Users.SingleOrDefaultAsync(u => u.Sub == sub);
}
