using ASP_NET_Tp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers;

public class RentalController : Controller
{
    private readonly RentalDbContext _rentalDb;
    private readonly CatalogDbContext _catalogDb;
    private readonly RentalService _rentalService;

    public RentalController(
        RentalDbContext rentalDb,
        CatalogDbContext catalogDb,
        RentalService rentalService)
    {
        _rentalDb = rentalDb;
        _catalogDb = catalogDb;
        _rentalService = rentalService;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rentalDb.Rentals
            .AsNoTracking()
            .Include(r => r.Customer)
                .ThenInclude(c => c!.MembershipType)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var moviesById = await _catalogDb.Movies
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        var history = rentals.Select(r =>
        {
            moviesById.TryGetValue(r.MovieId, out var movie);
            return new RentalHistoryViewModel
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieName = movie?.Name ?? $"Film #{r.MovieId} (supprimÃ©)",
                MovieIsAvailable = movie?.IsAvailable ?? true,
                CustomerName = r.Customer?.Name ?? "Client inconnu",
                MembershipName = r.Customer?.MembershipType?.Name ?? "Aucun",
                DiscountPercent = r.Customer?.MembershipType?.DiscountPercent ?? 0,
                RentedAt = r.RentedAt
            };
        }).ToList();

        ViewBag.StatusMessage = TempData["StatusMessage"] as string;
        ViewBag.IsError = (bool)(TempData["IsError"] ?? false);

        return View(history);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int rentalId)
    {
        var result = await _rentalService.ReturnMovieAsync(rentalId);

        TempData["StatusMessage"] = result.Message;
        TempData["IsError"] = !result.Success;

        return RedirectToAction(nameof(Index));
    }
}

