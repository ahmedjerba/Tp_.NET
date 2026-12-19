using ASP_NET_Tp.Models;
using ASP_NET_Tp.ViewModels;

namespace ASP_NET_Tp.Services;

public interface IMovieService
{
    Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllSortedAsync();
    Task<IEnumerable<Movie>> GetByGenreIdAsync(Guid genreId);
    Task<List<Movie>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
}