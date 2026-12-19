using ASP_NET_Tp.Data;
using ASP_NET_Tp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Repositories;

public class MovieRepository : GenericRepository<Movie, CatalogDbContext>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context) { }

    public async Task<IEnumerable<Movie>> GetByGenreAsync(Guid genreId)
        => await _dbSet
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    public async Task<IEnumerable<Movie>> GetAvailableAsync()
        => await _dbSet
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .ToListAsync();
}
