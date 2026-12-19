using ASP_NET_Tp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers;

public class MovieController : Controller
{
    private readonly CatalogDbContext _context;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviewService;

    public MovieController(
        CatalogDbContext context,
        RentalDbContext rentalDb,
        RentalService rentalService,
        ReviewService reviewService)
    {
        _context = context;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    public async Task<IActionResult> Index(string? sortOrder, string? searchString, int page = 1, int pageSize = 5)
    {
        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);

        SetIndexViewData(sortOrder, searchString, pageSize);

        var moviesQuery = ApplySearchAndSort(_context.Movies.AsNoTracking().Include(m => m.Genre), searchString, sortOrder);

        var totalItems = await moviesQuery.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Min(page, totalPages);

        var movies = await moviesQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewData["PageNumber"] = page;
        ViewData["TotalPages"] = totalPages;
        ViewData["TotalItems"] = totalItems;

        return View(movies);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie == null) return NotFound();

        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviewService.GetByMovieIdAsync(movie.Id),
            AverageRating = await _reviewService.GetAverageRatingAsync(movie.Id),
            Customers = await LoadCustomersSelectListAsync(),
            StatusMessage = TempData["StatusMessage"] as string,
            IsError = (bool)(TempData["IsError"] ?? false)
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId, int customerId)
    {
        var result = await _rentalService.RentMovieAsync(movieId, customerId);
        SetStatusMessage(result.Success, result.Message);

        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int movieId, string author, int rating, string comment, string? tags, string? language, bool isSpoiler = false)
    {
        var extra = new Dictionary<string, object>();
        if (!string.IsNullOrWhiteSpace(language)) extra["language"] = language.Trim();
        if (isSpoiler) extra["spoiler"] = true;

        var review = new MovieReview
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment?.Trim() ?? string.Empty,
            Tags = string.IsNullOrWhiteSpace(tags)
                ? new List<string>()
                : tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Extra = extra,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await _reviewService.CreateAsync(review);
        SetStatusMessage(
            saved,
            saved ? "Avis ajoutÃ© avec succÃ¨s !" : "L'avis n'a pas pu Ãªtre enregistrÃ© dans MongoDB (serveur hors ligne)."
        );

        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    public IActionResult Create()
    {
        ViewData["GenreId"] = LoadGenresSelectList();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        movie.IsAvailable = true;

        if (ModelState.IsValid)
        {
            _context.Add(movie);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["GenreId"] = LoadGenresSelectList(movie.GenreId);
        return View(movie);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        ViewData["GenreId"] = LoadGenresSelectList(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(movie);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Movies.Any(e => e.Id == movie.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        ViewData["GenreId"] = LoadGenresSelectList(movie.GenreId);
        return View(movie);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie == null) return NotFound();

        return View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _context.Movies.FindAsync(id);
        if (movie != null)
        {
            _context.Movies.Remove(movie);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    #region MÃ©thodes utilitaires privÃ©es

    private SelectList LoadGenresSelectList(Guid? selectedGenreId = null) =>
        new(_context.Genres.AsNoTracking().OrderBy(g => g.Name), "Id", "Name", selectedGenreId);

    private Task<List<SelectListItem>> LoadCustomersSelectListAsync() =>
        _rentalDb.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

    private void SetStatusMessage(bool success, string message)
    {
        TempData["StatusMessage"] = message;
        TempData["IsError"] = !success;
    }

    private void SetIndexViewData(string? sortOrder, string? searchString, int pageSize)
    {
        ViewData["CurrentSort"] = sortOrder;
        ViewData["CurrentSearch"] = searchString;
        ViewData["NameSortParm"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSortParm"] = sortOrder == "genre_asc" ? "genre_desc" : "genre_asc";
        ViewData["PageSize"] = pageSize;
    }

    private static IQueryable<Movie> ApplySearchAndSort(IQueryable<Movie> query, string? searchString, string? sortOrder)
    {
        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim().ToLower();
            query = query.Where(m =>
                m.Name.ToLower().Contains(term) ||
                (m.Genre != null && m.Genre.Name.ToLower().Contains(term)));
        }

        return sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre_asc" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };
    }

    #endregion
}

