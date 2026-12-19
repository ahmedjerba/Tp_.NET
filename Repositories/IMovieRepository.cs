using ASP_NET_Tp.Data;
using ASP_NET_Tp.Models;

namespace ASP_NET_Tp.Repositories;

public interface IMovieRepository : IGenericRepository<Movie, CatalogDbContext>
{
    Task<IEnumerable<Movie>> GetByGenreAsync(Guid genreId);
    Task<IEnumerable<Movie>> GetAvailableAsync();
}
