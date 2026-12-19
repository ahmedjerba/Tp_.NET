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
        Console.WriteLine("=== SQL BONNE VERSION (Exécution différée) ===");
        Console.WriteLine(sql);

        Console.WriteLine("=== SQL MAUVAISE VERSION (ToList() trop tôt) ===");
        Console.WriteLine(query.ToQueryString());
        var badResult = query.ToList()
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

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

    public async Task<(List<Movie> Movies, int TotalItems, int TotalPages, int CurrentPage)> GetPagedIndexAsync(string? sortOrder, string? searchString, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);

        var query = _movieRepo.Query().AsNoTracking().Include(m => m.Genre).AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim().ToLower();
            query = query.Where(m =>
                m.Name.ToLower().Contains(term) ||
                (m.Genre != null && m.Genre.Name.ToLower().Contains(term)));
        }

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre_asc" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Min(page, totalPages);

        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (movies, totalItems, totalPages, page);
    }

    public async Task<Movie?> GetDetailsByIdAsync(int id)
        => await _movieRepo.Query().AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public async Task<Movie?> GetByIdAsync(int id)
        => await _movieRepo.GetByIdAsync(id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movieRepo.AddAsync(movie);
        await _movieRepo.SaveChangesAsync();
    }

    public async Task UpdateAsync(Movie movie)
    {
        await _movieRepo.UpdateAsync(movie);
        await _movieRepo.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await _movieRepo.GetByIdAsync(id);
        if (movie != null)
        {
            await _movieRepo.DeleteAsync(movie);
            await _movieRepo.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(int id)
        => await _movieRepo.Query().AnyAsync(m => m.Id == id);

    public async Task<List<Genre>> GetAllGenresAsync()
        => await _genreRepo.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public async Task CreateGenreAsync(Genre genre)
    {
        if (genre.Id == Guid.Empty) genre.Id = Guid.NewGuid();
        await _genreRepo.AddAsync(genre);
        await _genreRepo.SaveChangesAsync();
    }
}