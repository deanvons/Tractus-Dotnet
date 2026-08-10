namespace Tractus.Persistence;

/* The shared CRUD contract every entity in this codebase needs identically. Notice
 * Update and Delete are NOT async — see EfRepository<T> for why. */
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task AddAsync(T entity);
    void Update(T entity);
    void Delete(T entity);
}
