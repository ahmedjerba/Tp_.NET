using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Repositories;

public class GenericRepository<T, TContext> : IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    protected readonly TContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(TContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(object id)
        => await _dbSet.FindAsync(id);

    public async Task<IEnumerable<T>> GetAllAsync()
        => await _dbSet.ToListAsync();

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => await _dbSet.Where(predicate).ToListAsync();

    public async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public Task<T> UpdateAsync(T entity)
    {
        _dbSet.Update(entity);
        return Task.FromResult(entity);
    }

    public Task<T> DeleteAsync(T entity)
    {
        _dbSet.Remove(entity);
        return Task.FromResult(entity);
    }

    public IQueryable<T> Query()
        => _dbSet.AsQueryable();

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}
