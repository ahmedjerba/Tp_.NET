using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ReviewService _reviewService;

public MovieController(ApplicationDbContext context, ReviewService reviewService)
{
    _context = context;
    _reviewService = reviewService;
}

        // GET: Movie
        // GET: Movie?sortOrder=name_desc&page=1&pageSize=5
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
        // GET: Movie/Details/5
public async Task<IActionResult> Details(int? id)
{
    if (id == null) return NotFound();

    var movie = await _context.Movies
        .Include(m => m.Genre)
        .FirstOrDefaultAsync(m => m.Id == id);
    if (movie == null) return NotFound();

    ViewBag.Reviews = await _reviewService.GetByMovieIdAsync(movie.Id);
    return View(movie);
}
// POST: Movie/AddReview
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AddReview(int movieId, string author, int rating, string comment, string? tags)
{
    var review = new MovieReview
    {
        MovieId = movieId,
        Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
        Rating = Math.Clamp(rating, 1, 5),
        Comment = comment?.Trim() ?? string.Empty,
        Tags = string.IsNullOrWhiteSpace(tags)
            ? new List<string>()
            : tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        CreatedAt = DateTime.UtcNow
    };

    await _reviewService.CreateAsync(review);
    return RedirectToAction(nameof(Details), new { id = movieId });
}

        // GET: Movie/Create
        public IActionResult Create()
        {
            // Préparation de la liste déroulante des genres (SelectList)
            ViewData["GenreId"] = new SelectList(_context.Genres, "Id", "Name");
            return View();
        }

        // POST: Movie/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,GenreId")] Movie movie)
        {
            if (ModelState.IsValid)
            {
                _context.Add(movie);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["GenreId"] = new SelectList(_context.Genres, "Id", "Name", movie.GenreId);
            return View(movie);
        }

        // GET: Movie/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var movie = await _context.Movies.FindAsync(id);
            if (movie == null) return NotFound();

            ViewData["GenreId"] = new SelectList(_context.Genres, "Id", "Name", movie.GenreId);
            return View(movie);
        }

        // POST: Movie/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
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
            ViewData["GenreId"] = new SelectList(_context.Genres, "Id", "Name", movie.GenreId);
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
}