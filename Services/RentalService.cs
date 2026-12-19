using ASP_NET_Tp.Data;
using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;
using ASP_NET_Tp.Repositories;
using ASP_NET_Tp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Services;

public class RentalResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Rental? Rental { get; set; }
}

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movieRepo;
    private readonly IGenericRepository<Rental, RentalDbContext> _rentalRepo;
    private readonly IGenericRepository<Customer, RentalDbContext> _customerRepo;
    private readonly ILogger<RentalService> _logger;

    public RentalService(
        IMovieRepository movieRepo,
        IGenericRepository<Rental, RentalDbContext> rentalRepo,
        IGenericRepository<Customer, RentalDbContext> customerRepo,
        ILogger<RentalService> logger)
    {
        _movieRepo = movieRepo;
        _rentalRepo = rentalRepo;
        _customerRepo = customerRepo;
        _logger = logger;
    }

    public async Task<RentalResult> RentMovieAsync(int movieId, int customerId)
    {
        var movie = await _movieRepo.GetByIdAsync(movieId);
        if (movie == null)
            return new RentalResult { Success = false, Message = "Film introuvable dans le catalogue." };

        if (!movie.IsAvailable)
            return new RentalResult { Success = false, Message = "Ce film n'est plus disponible à la location." };

        var customer = await _customerRepo.Query()
            .Include(c => c.MembershipType)
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer == null)
            return new RentalResult { Success = false, Message = "Client introuvable dans le système de location." };

        movie.IsAvailable = false;
        try
        {
            await _movieRepo.SaveChangesAsync();
            _logger.LogInformation("Base 1 : Film {MovieId} marqué comme indisponible.", movieId);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Conflit de concurrence lors de la location du film {MovieId}.", movieId);
            return new RentalResult
            {
                Success = false,
                Message = "Ce film vient tout juste d'être loué par un autre utilisateur."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du catalogue (Base 1).");
            return new RentalResult { Success = false, Message = $"Erreur d'accès au catalogue : {ex.Message}" };
        }

        var rental = new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        };

        try
        {
            await _rentalRepo.AddAsync(rental);
            await _rentalRepo.SaveChangesAsync();
            _logger.LogInformation("Base 2 : Location {RentalId} créée pour le client {CustomerId}.", rental.Id, customerId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec sur la Base 2. Compensation en cours pour le film {MovieId}...", movieId);
            await CompensateMovieAvailabilityAsync(movie, isAvailable: true);

            return new RentalResult
            {
                Success = false,
                Message = $"La location a échoué ({ex.Message}). L'état du film a été restauré par compensation."
            };
        }

        var discount = customer.MembershipType?.DiscountPercent ?? 0;
        var discountInfo = discount > 0 ? $" (remise {customer.MembershipType!.Name} de {discount}% appliquée)" : "";

        return new RentalResult
        {
            Success = true,
            Message = $"Le film '{movie.Name}' a été loué avec succès à {customer.Name}{discountInfo} !",
            Rental = rental
        };
    }

    public async Task<RentalResult> ReturnMovieAsync(int rentalId)
    {
        var rental = await _rentalRepo.GetByIdAsync(rentalId);
        if (rental == null)
            return new RentalResult { Success = false, Message = "Location introuvable." };

        var movie = await _movieRepo.GetByIdAsync(rental.MovieId);
        if (movie == null)
            return new RentalResult { Success = false, Message = "Film associé introuvable dans le catalogue." };

        if (movie.IsAvailable)
            return new RentalResult { Success = false, Message = $"Le film '{movie.Name}' est déjà marqué comme disponible." };

        movie.IsAvailable = true;
        try
        {
            await _movieRepo.SaveChangesAsync();
            _logger.LogInformation("Retour effectué : Film {MovieId} remis à disponible.", movie.Id);

            return new RentalResult
            {
                Success = true,
                Message = $"Le film '{movie.Name}' a été retourné et est de nouveau disponible."
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult { Success = false, Message = "Conflit de concurrence : le statut du film a déjà été modifié." };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du retour du film {MovieId}.", movie.Id);
            return new RentalResult { Success = false, Message = $"Erreur lors du retour : {ex.Message}" };
        }
    }

    public async Task<List<Rental>> GetLastRentalsAsync(int customerId, int n)
        => await _rentalRepo.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var grouped = await _rentalRepo.Query()
            .AsNoTracking()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(top)
            .ToListAsync();

        var movieIds = grouped.Select(g => g.MovieId).ToList();
        var titlesById = await _movieRepo.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return grouped.Select(g => new MostRentedMovieVm
        {
            MovieId = g.MovieId,
            MovieTitle = titlesById.TryGetValue(g.MovieId, out var title) ? title : $"Film #{g.MovieId}",
            RentalCount = g.Count
        }).ToList();
    }

    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedMovieIds = await _rentalRepo.Query()
            .AsNoTracking()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        return await _movieRepo.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => !rentedMovieIds.Contains(m.Id))
            .ToListAsync();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var counts = await _customerRepo.Query()
            .AsNoTracking()
            .Select(c => c.Rentals.Count)
            .ToListAsync();

        return counts.Count == 0 ? 0 : counts.Average();
    }

    public async Task<List<CustomerRentalHistoryVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentalRepo.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titlesById = await _movieRepo.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals.Select(r => new CustomerRentalHistoryVm
        {
            RentalId = r.Id,
            MovieTitle = titlesById.TryGetValue(r.MovieId, out var title) ? title : $"Film #{r.MovieId}",
            RentedAt = r.RentedAt
        }).ToList();
    }

    public async Task<List<Customer>> GetAllCustomersAsync()
        => await _customerRepo.Query().AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<List<RentalHistoryViewModel>> GetAllRentalsHistoryAsync()
    {
        var rentals = await _rentalRepo.Query()
            .AsNoTracking()
            .Include(r => r.Customer)
                .ThenInclude(c => c!.MembershipType)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var moviesById = await _movieRepo.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        return rentals.Select(r =>
        {
            moviesById.TryGetValue(r.MovieId, out var movie);
            return new RentalHistoryViewModel
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieName = movie?.Name ?? $"Film #{r.MovieId} (supprimé)",
                MovieIsAvailable = movie?.IsAvailable ?? true,
                CustomerName = r.Customer?.Name ?? "Client inconnu",
                MembershipName = r.Customer?.MembershipType?.Name ?? "Aucun",
                DiscountPercent = r.Customer?.MembershipType?.DiscountPercent ?? 0,
                RentedAt = r.RentedAt
            };
        }).ToList();
    }

    public async Task<(RentalHistoryViewModel? Rental, bool Forbidden)> GetRentalDetailsAsync(int rentalId, int? currentCustomerId, bool isAdmin)
    {
        var rental = await _rentalRepo.Query()
            .AsNoTracking()
            .Include(r => r.Customer)
                .ThenInclude(c => c!.MembershipType)
            .FirstOrDefaultAsync(r => r.Id == rentalId);

        if (rental == null)
            return (null, false);

        if (!isAdmin && rental.CustomerId != currentCustomerId)
            return (null, true);

        var movie = await _movieRepo.GetByIdAsync(rental.MovieId);
        var vm = new RentalHistoryViewModel
        {
            RentalId = rental.Id,
            MovieId = rental.MovieId,
            MovieName = movie?.Name ?? $"Film #{rental.MovieId}",
            MovieIsAvailable = movie?.IsAvailable ?? true,
            CustomerName = rental.Customer?.Name ?? "Client inconnu",
            MembershipName = rental.Customer?.MembershipType?.Name ?? "Aucun",
            DiscountPercent = rental.Customer?.MembershipType?.DiscountPercent ?? 0,
            RentedAt = rental.RentedAt
        };

        return (vm, false);
    }

    private async Task CompensateMovieAvailabilityAsync(Movie movie, bool isAvailable)
    {
        try
        {
            movie.IsAvailable = isAvailable;
            await _movieRepo.SaveChangesAsync();
            _logger.LogInformation("Compensation réussie pour le film {MovieId}.", movie.Id);
        }
        catch (Exception compEx)
        {
            _logger.LogCritical(compEx, "Échec critique de compensation pour le film {MovieId} !", movie.Id);
        }
    }
}
