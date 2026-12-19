using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviewService;

    public MovieController(
        ApplicationDbContext context,
        RentalDbContext rentalDb,
        RentalService rentalService,
        ReviewService reviewService)
    {
        _context = context;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    // GET: Movie
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;

        ViewData["CurrentSort"] = sortOrder;
        ViewData["NameSortParm"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSortParm"] = sortOrder == "genre_asc" ? "genre_desc" : "genre_asc";
        ViewData["PageSize"] = pageSize;

        var moviesQuery = _context.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .AsQueryable();

        moviesQuery = sortOrder switch
        {
            "name_desc" => moviesQuery.OrderByDescending(m => m.Name),
            "genre_asc" => moviesQuery.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => moviesQuery.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => moviesQuery.OrderBy(m => m.Name)
        };

        var totalItems = await moviesQuery.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));

        if (page > totalPages) page = totalPages;

        var movies = await moviesQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewData["PageNumber"] = page;
        ViewData["TotalPages"] = totalPages;
        ViewData["TotalItems"] = totalItems;

        return View(movies);
    }

    // GET: Movie/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie == null) return NotFound();

        var reviews = await _reviewService.GetByMovieIdAsync(movie.Id);
        var averageRating = await _reviewService.GetAverageRatingAsync(movie.Id);

        var customers = await _rentalDb.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            })
            .ToListAsync();

        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = reviews,
            AverageRating = averageRating,
            Customers = customers,
            StatusMessage = TempData["StatusMessage"] as string,
            IsError = (bool)(TempData["IsError"] ?? false)
        };

        return View(viewModel);
    }

    // POST: Movie/Rent
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId, int customerId)
    {
        var result = await _rentalService.RentMovieAsync(movieId, customerId);

        TempData["StatusMessage"] = result.Message;
        TempData["IsError"] = !result.Success;

        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    // POST: Movie/AddReview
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
        if (saved)
        {
            TempData["StatusMessage"] = "Avis ajouté avec succès !";
            TempData["IsError"] = false;
        }
        else
        {
            TempData["StatusMessage"] = "L'avis n'a pas pu être enregistré dans MongoDB (serveur hors ligne).";
            TempData["IsError"] = true;
        }

        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    // GET: Movie/Create
    public IActionResult Create()
    {
        ViewData["GenreId"] = new SelectList(_context.Genres.AsNoTracking(), "Id", "Name");
        return View();
    }

    // POST: Movie/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        // IsAvailable positionné à true à la création (le champ n’est pas saisi par l’utilisateur)
        movie.IsAvailable = true;

        if (ModelState.IsValid)
        {
            _context.Add(movie);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["GenreId"] = new SelectList(_context.Genres.AsNoTracking(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    // GET: Movie/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        ViewData["GenreId"] = new SelectList(_context.Genres.AsNoTracking(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    // POST: Movie/Edit/5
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
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }
        ViewData["GenreId"] = new SelectList(_context.Genres.AsNoTracking(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    // GET: Movie/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _context.Movies
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();

        return View(movie);
    }

    // POST: Movie/Delete/5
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
}
