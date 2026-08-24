using System.Security.Claims;
using Tractus.Domain;

namespace Tractus.Services;

public interface IUserService
{
    Task<User?> GetByIdAsync(Guid id);
    Task AddAsync(User user);

    // NOTE (phase-13): idempotent JIT provisioning for GET /User/me. First call for a
    // given Keycloak identity creates a User + linked UserProfile from the token's
    // claims; every later call just resolves and returns them. Returns UserProfile, not
    // User, because GET /User/me's response needs both — see UserWithProfileResponse.
    Task<UserProfile> FindOrProvisionAsync(ClaimsPrincipal principal);
}
