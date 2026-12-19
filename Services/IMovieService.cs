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

    Task<(List<Movie> Movies, int TotalItems, int TotalPages, int CurrentPage)> GetPagedIndexAsync(string? sortOrder, string? searchString, int page, int pageSize);
    Task<Movie?> GetDetailsByIdAsync(int id);
    Task<Movie?> GetByIdAsync(int id);
    Task CreateAsync(Movie movie);
    Task UpdateAsync(Movie movie);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<List<Genre>> GetAllGenresAsync();
    Task CreateGenreAsync(Genre genre);
}
