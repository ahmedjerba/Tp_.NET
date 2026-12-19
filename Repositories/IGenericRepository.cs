using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Repositories;

public interface IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    Task<T?> GetByIdAsync(object id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task<T> AddAsync(T entity);
    Task<T> UpdateAsync(T entity);
    Task<T> DeleteAsync(T entity);
    IQueryable<T> Query();
    Task SaveChangesAsync();
}
