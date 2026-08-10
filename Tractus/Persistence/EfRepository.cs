using Microsoft.EntityFrameworkCore;

namespace Tractus.Persistence;

/* Written once, shared by every entity's repository. Compare this to how much of
 * ExerciseRepository and SessionRepository is left after inheriting from this class —
 * that difference is exactly the boilerplate this class removes. */
public class EfRepository<T> : IRepository<T> where T : class
{
    // protected, not private — subclasses need direct access to run their own
    // entity-specific LINQ queries (see ExerciseRepository.FindByCategoryAsync).
    protected readonly TractusDbContext Context;

    public EfRepository(TractusDbContext context)
    {
        Context = context;
    }

    public async Task<T?> GetByIdAsync(Guid id) => await Context.Set<T>().FindAsync(id);

    /* virtual — the one deliberate seam in this class. SessionRepository overrides this
     * to add an .Include() chain the generic version has no way to know about; every
     * other entity uses this implementation unchanged. */
    public virtual async Task<IReadOnlyList<T>> GetAllAsync() => await Context.Set<T>().ToListAsync();

    public async Task AddAsync(T entity)
    {
        await Context.Set<T>().AddAsync(entity);
        await Context.SaveChangesAsync();
    }

    /* NOTE: Update() and Delete() are synchronous, unlike the three methods above.
     * DbSet<T>.Update()/.Remove() only change in-memory change-tracking state — no
     * database round-trip happens until SaveChanges() runs, which this method still
     * calls synchronously. That SaveChanges() call is a real database write, so there's
     * a genuine argument these should be async too — see the phase-06 README's
     * Challenge 1. */
    public void Update(T entity)
    {
        Context.Set<T>().Update(entity);
        Context.SaveChanges();
    }

    public void Delete(T entity)
    {
        Context.Set<T>().Remove(entity);
        Context.SaveChanges();
    }
}
