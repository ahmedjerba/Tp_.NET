using Microsoft.AspNetCore.Mvc;
using ASP_NET_Tp.Data;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Repositories;

namespace ASP_NET_Tp.Controllers;

public class GenreController : Controller
{
    private readonly IGenericRepository<Genre, CatalogDbContext> _genreRepo;

    public GenreController(IGenericRepository<Genre, CatalogDbContext> genreRepo) => _genreRepo = genreRepo;

    public async Task<IActionResult> Index() =>
        View(await _genreRepo.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        if (genre.Id == Guid.Empty)
        {
            genre.Id = Guid.NewGuid();
        }

        await _genreRepo.AddAsync(genre);
        await _genreRepo.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
