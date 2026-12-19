using ASP_NET_Tp.Data;
using ASP_NET_Tp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Services;

public class RentalResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Rental? Rental { get; set; }
}

public class RentalService
{
    private readonly CatalogDbContext _catalogDb;
    private readonly RentalDbContext _rentalDb;
    private readonly ILogger<RentalService> _logger;

    public RentalService(CatalogDbContext catalogDb, RentalDbContext rentalDb, ILogger<RentalService> logger)
    {
        _catalogDb = catalogDb;
        _rentalDb = rentalDb;
        _logger = logger;
    }

    public async Task<RentalResult> RentMovieAsync(int movieId, int customerId)
    {
        var movie = await _catalogDb.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie == null)
            return new RentalResult { Success = false, Message = "Film introuvable dans le catalogue." };

        if (!movie.IsAvailable)
            return new RentalResult { Success = false, Message = "Ce film n'est plus disponible Ã  la location." };

        var customer = await _rentalDb.Customers
            .Include(c => c.MembershipType)
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer == null)
            return new RentalResult { Success = false, Message = "Client introuvable dans le systÃ¨me de location." };

        movie.IsAvailable = false;
        try
        {
            await _catalogDb.SaveChangesAsync();
            _logger.LogInformation("Base 1 : Film {MovieId} marquÃ© comme indisponible.", movieId);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Conflit de concurrence lors de la location du film {MovieId}.", movieId);
            return new RentalResult
            {
                Success = false,
                Message = "Ce film vient tout juste d'Ãªtre louÃ© par un autre utilisateur."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise Ã  jour du catalogue (Base 1).");
            return new RentalResult { Success = false, Message = $"Erreur d'accÃ¨s au catalogue : {ex.Message}" };
        }

        var rental = new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        };

        try
        {
            _rentalDb.Rentals.Add(rental);
            await _rentalDb.SaveChangesAsync();
            _logger.LogInformation("Base 2 : Location {RentalId} crÃ©Ã©e pour le client {CustomerId}.", rental.Id, customerId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ã‰chec sur la Base 2. Compensation en cours pour le film {MovieId}...", movieId);
            await CompensateMovieAvailabilityAsync(movie, isAvailable: true);

            return new RentalResult
            {
                Success = false,
                Message = $"La location a Ã©chouÃ© ({ex.Message}). L'Ã©tat du film a Ã©tÃ© restaurÃ© par compensation."
            };
        }

        var discount = customer.MembershipType?.DiscountPercent ?? 0;
        var discountInfo = discount > 0 ? $" (remise {customer.MembershipType!.Name} de {discount}% appliquÃ©e)" : "";

        return new RentalResult
        {
            Success = true,
            Message = $"Le film '{movie.Name}' a Ã©tÃ© louÃ© avec succÃ¨s Ã  {customer.Name}{discountInfo} !",
            Rental = rental
        };
    }

    public async Task<RentalResult> ReturnMovieAsync(int rentalId)
    {
        var rental = await _rentalDb.Rentals.FirstOrDefaultAsync(r => r.Id == rentalId);
        if (rental == null)
            return new RentalResult { Success = false, Message = "Location introuvable." };

        var movie = await _catalogDb.Movies.FirstOrDefaultAsync(m => m.Id == rental.MovieId);
        if (movie == null)
            return new RentalResult { Success = false, Message = "Film associÃ© introuvable dans le catalogue." };

        if (movie.IsAvailable)
            return new RentalResult { Success = false, Message = $"Le film '{movie.Name}' est dÃ©jÃ  marquÃ© comme disponible." };

        movie.IsAvailable = true;
        try
        {
            await _catalogDb.SaveChangesAsync();
            _logger.LogInformation("Retour effectuÃ© : Film {MovieId} remis Ã  disponible.", movie.Id);

            return new RentalResult
            {
                Success = true,
                Message = $"Le film '{movie.Name}' a Ã©tÃ© retournÃ© et est de nouveau disponible."
            };
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult { Success = false, Message = "Conflit de concurrence : le statut du film a dÃ©jÃ  Ã©tÃ© modifiÃ©." };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du retour du film {MovieId}.", movie.Id);
            return new RentalResult { Success = false, Message = $"Erreur lors du retour : {ex.Message}" };
        }
    }

    private async Task CompensateMovieAvailabilityAsync(Movie movie, bool isAvailable)
    {
        try
        {
            movie.IsAvailable = isAvailable;
            await _catalogDb.SaveChangesAsync();
            _logger.LogInformation("Compensation rÃ©ussie pour le film {MovieId}.", movie.Id);
        }
        catch (Exception compEx)
        {
            _logger.LogCritical(compEx, "Ã‰chec critique de compensation pour le film {MovieId} !", movie.Id);
        }
    }
}

