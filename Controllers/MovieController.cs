using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IRentalService _rentalService;
    private readonly ReviewService _reviewService;

    public MovieController(
        IMovieService movieService,
        IRentalService rentalService,
        ReviewService reviewService)
    {
        _movieService = movieService;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    public async Task<IActionResult> TestPagination()
    {
        var genreId = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");
        var movies = await _movieService.GetAvailableByGenrePagedAsync(genreId, "name_asc", 1, 2);
        return Json(movies.Select(m => m.Name));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? sortOrder, string? searchString, int page = 1, int pageSize = 5)
    {
        var (movies, totalItems, totalPages, currentPage) =
            await _movieService.GetPagedIndexAsync(sortOrder, searchString, page, pageSize);

        ViewData["CurrentSort"] = sortOrder;
        ViewData["CurrentSearch"] = searchString;
        ViewData["NameSortParm"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSortParm"] = sortOrder == "genre_asc" ? "genre_desc" : "genre_asc";
        ViewData["PageSize"] = pageSize;
        ViewData["PageNumber"] = currentPage;
        ViewData["TotalPages"] = totalPages;
        ViewData["TotalItems"] = totalItems;

        return View(movies);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _movieService.GetDetailsByIdAsync(id.Value);
        if (movie == null) return NotFound();

        var customers = await _rentalService.GetAllCustomersAsync();
        var viewModel = new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviewService.GetByMovieIdAsync(movie.Id),
            AverageRating = await _reviewService.GetAverageRatingAsync(movie.Id),
            Customers = customers.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            }).ToList(),
            StatusMessage = TempData["StatusMessage"] as string,
            IsError = (bool)(TempData["IsError"] ?? false)
        };

        return View(viewModel);
    }

    [Authorize]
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
            saved ? "Avis ajouté avec succès !" : "L'avis n'a pas pu être enregistré dans MongoDB (serveur hors ligne)."
        );

        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        ViewData["GenreId"] = new SelectList(await _movieService.GetAllGenresAsync(), "Id", "Name");
        return View();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (ModelState.IsValid)
        {
            await _movieService.CreateAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        ViewData["GenreId"] = new SelectList(await _movieService.GetAllGenresAsync(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _movieService.GetByIdAsync(id.Value);
        if (movie == null) return NotFound();

        ViewData["GenreId"] = new SelectList(await _movieService.GetAllGenresAsync(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                await _movieService.UpdateAsync(movie);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _movieService.ExistsAsync(movie.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        ViewData["GenreId"] = new SelectList(await _movieService.GetAllGenresAsync(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _movieService.GetDetailsByIdAsync(id.Value);
        if (movie == null) return NotFound();

        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private void SetStatusMessage(bool success, string message)
    {
        TempData["StatusMessage"] = message;
        TempData["IsError"] = !success;
    }
}
