using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Services;
using ASP_NET_Tp.ViewModels;

namespace ASP_NET_Tp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentalService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentalService, UserManager<ApplicationUser> userManager)
    {
        _rentalService = rentalService;
        _userManager = userManager;
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index()
    {
        var history = await _rentalService.GetAllRentalsHistoryAsync();
        ViewBag.StatusMessage = TempData["StatusMessage"] as string;
        ViewBag.IsError = (bool)(TempData["IsError"] ?? false);
        return View(history);
    }

    public async Task<IActionResult> MesLocations()
    {
        var user = await GetCurrentUserAsync();
        if (user?.CustomerId == null)
            return View(new List<CustomerRentalHistoryVm>());

        var history = await _rentalService.GetRentalHistoryAsync(user.CustomerId.Value);
        ViewBag.StatusMessage = TempData["StatusMessage"] as string;
        ViewBag.IsError = (bool)(TempData["IsError"] ?? false);
        return View(history);
    }

    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var user = await GetCurrentUserAsync();
        if (user?.CustomerId == null)
        {
            TempData["StatusMessage"] = "Profil client introuvable pour cet utilisateur.";
            TempData["IsError"] = true;
            return RedirectToAction(nameof(MesLocations));
        }

        var result = await _rentalService.RentMovieAsync(movieId, user.CustomerId.Value);
        TempData["StatusMessage"] = result.Message;
        TempData["IsError"] = !result.Success;

        return RedirectToAction(nameof(MesLocations));
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await GetCurrentUserAsync();
        var isAdmin = User.IsInRole("Admin");

        var (rental, forbidden) = await _rentalService.GetRentalDetailsAsync(id, user?.CustomerId, isAdmin);
        if (forbidden) return Forbid();
        if (rental == null) return NotFound();

        return View(rental);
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

    private async Task<ApplicationUser?> GetCurrentUserAsync()
    {
        var userId = _userManager.GetUserId(User);
        return userId == null ? null : await _userManager.FindByIdAsync(userId);
    }
}
