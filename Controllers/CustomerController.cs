using ASP_NET_Tp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;

namespace ASP_NET_Tp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _db;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(RentalDbContext db, ILogger<CustomerController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string method = "include")
    {
        var queryInclude = _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        var querySelect = _db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipTypeName = c.MembershipType != null ? c.MembershipType.Name : "Sans abonnement",
                DiscountPercent = c.MembershipType != null ? c.MembershipType.DiscountPercent : 0
            });

        var sqlInclude = queryInclude.ToQueryString();
        var sqlSelect = querySelect.ToQueryString();

        _logger.LogDebug("SQL gÃ©nÃ©rÃ© (Include) :\n{SqlInclude}", sqlInclude);
        _logger.LogDebug("SQL gÃ©nÃ©rÃ© (Select ViewModel) :\n{SqlSelect}", sqlSelect);

        ViewBag.SqlInclude = sqlInclude;
        ViewBag.SqlSelect = sqlSelect;
        ViewBag.SelectedMethod = method;

        if (method.Equals("select", StringComparison.OrdinalIgnoreCase))
        {
            var vmList = await querySelect.ToListAsync();
            return View(vmList);
        }
        else
        {
            var customers = await queryInclude.ToListAsync();
            var vmList = customers.Select(c => new CustomerViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipTypeName = c.MembershipType?.Name ?? "Sans abonnement",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();
            return View(vmList);
        }
    }

    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            LoadMemberships();
            return View(c);
        }

        _db.Customers.Add(c);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem
            {
                Text = $"{m.Name} ({m.DiscountPercent}% de remise)",
                Value = m.Id.ToString()
            })
            .ToList();
    }
}

