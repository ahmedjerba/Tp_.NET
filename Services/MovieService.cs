using ASP_NET_Tp.Data;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Repositories;
using ASP_NET_Tp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movieRepo;
    private readonly IGenericRepository<Genre, CatalogDbContext> _genreRepo;

    public MovieService(
        IMovieRepository movieRepo,
        IGenericRepository<Genre, CatalogDbContext> genreRepo)
    {
        _movieRepo = movieRepo;
        _genreRepo = genreRepo;
    }

    public async Task<List<Movie>> GetMoviesByGenreNameAsync(string genreName)
        => await _movieRepo.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Genre != null && m.Genre.Name == genreName)
            .ToListAsync();

    public async Task<List<Movie>> GetAllSortedAsync()
        => await _movieRepo.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    public async Task<IEnumerable<Movie>> GetByGenreIdAsync(Guid genreId)
        => await _movieRepo.GetByGenreAsync(genreId);

    public async Task<List<Movie>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder, int page, int pageSize)
    {
        var query = _movieRepo.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable && m.GenreId == genreId);

        query = sortOrder == "name_desc"
            ? query.OrderByDescending(m => m.Name)
            : query.OrderBy(m => m.Name);

        var pagedQuery = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        var sql = pagedQuery.ToQueryString();
        Console.WriteLine(sql);

        return await pagedQuery.ToListAsync();
    }

    public async Task<List<MovieListItemVm>> GetMovieListAsync()
        => await _movieRepo.Query()
            .AsNoTracking()
            .Select(m => new MovieListItemVm
            {
                Name = m.Name,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    public async Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync()
        => await _genreRepo.Query()
            .AsNoTracking()
            .Select(g => new GenreMovieCountVm
            {
                GenreName = g.Name,
                MovieCount = g.Movies.Count
            })
            .OrderByDescending(x => x.MovieCount)
            .ToListAsync();

    public async Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = _movieRepo.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term));
        }

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return await query.OrderBy(m => m.Name).ToListAsync();
    }

    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        => !await _movieRepo.Query().AnyAsync(m => m.GenreId == genreId);
}