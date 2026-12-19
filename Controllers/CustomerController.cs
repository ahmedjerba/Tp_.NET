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

    // GET: Customer
    // On permet de tester les deux méthodes (Include ou Select) via le paramètre 'method'
    public async Task<IActionResult> Index(string method = "include")
    {
        // Méthode 1 : Include de la relation complète
        var queryInclude = _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        // Méthode 2 : Projection Select vers ViewModel (charge uniquement les colonnes utiles)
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

        // Affichage du SQL généré dans la console et logs (ToQueryString)
        var sqlInclude = queryInclude.ToQueryString();
        var sqlSelect = querySelect.ToQueryString();

        Console.WriteLine("================ [SQL GENERÉ - METHODE 1 : INCLUDE] ================");
        Console.WriteLine(sqlInclude);
        Console.WriteLine("================ [SQL GENERÉ - METHODE 2 : SELECT VIEWMODEL] ========");
        Console.WriteLine(sqlSelect);
        Console.WriteLine("====================================================================");

        _logger.LogInformation("SQL (Include):\n{SqlInclude}", sqlInclude);
        _logger.LogInformation("SQL (Select ViewModel):\n{SqlSelect}", sqlSelect);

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

    // GET: Customer/Create
    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    // POST: Customer/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer c)
    {
        if (!ModelState.IsValid)
        {
            // ModelState collecte les erreurs de liaison et de validation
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
