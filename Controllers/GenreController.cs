using ASP_NET_Tp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;

namespace ASP_NET_Tp.Controllers;

public class GenreController : Controller
{
    private readonly CatalogDbContext _db;

    public GenreController(CatalogDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Genres.AsNoTracking().ToListAsync());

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

        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}

