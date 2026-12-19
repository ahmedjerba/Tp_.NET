using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers;

public class GenreController : Controller
{
    private readonly IMovieService _movieService;

    public GenreController(IMovieService movieService) => _movieService = movieService;

    public async Task<IActionResult> Index() =>
        View(await _movieService.GetAllGenresAsync());

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View();

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _movieService.CreateGenreAsync(genre);
        return RedirectToAction(nameof(Index));
    }
}
