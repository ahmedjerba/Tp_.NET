using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ASP_NET_Tp.Services;

namespace ASP_NET_Tp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentalService;

    public RentalController(IRentalService rentalService)
    {
        _rentalService = rentalService;
    }

    public async Task<IActionResult> Index()
    {
        var history = await _rentalService.GetAllRentalsHistoryAsync();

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
