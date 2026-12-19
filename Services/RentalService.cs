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
    private readonly ApplicationDbContext _catalogDb;
    private readonly RentalDbContext _rentalDb;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalogDb, RentalDbContext rentalDb, ILogger<RentalService> logger)
    {
        _catalogDb = catalogDb;
        _rentalDb = rentalDb;
        _logger = logger;
    }

    /// <summary>
    /// Effectue la location d'un film en modifiant deux bases de données distinctes :
    /// Base 1 (Catalogue) : Movie.IsAvailable = false
    /// Base 2 (Location) : Ajout d'une entité Rental
    /// En cas d'erreur sur la deuxième base, applique un mécanisme de compensation (Saga).
    /// </summary>
    public async Task<RentalResult> RentMovieAsync(int movieId, int customerId)
    {
        // 1. Vérification dans le catalogue (Base 1)
        var movie = await _catalogDb.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie == null)
        {
            return new RentalResult { Success = false, Message = "Film introuvable dans le catalogue." };
        }

        if (!movie.IsAvailable)
        {
            return new RentalResult { Success = false, Message = "Ce film n'est plus disponible à la location." };
        }

        // 2. Vérification du client (Base 2)
        var customer = await _rentalDb.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null)
        {
            return new RentalResult { Success = false, Message = "Client introuvable dans le système de location." };
        }

        // 3. Modification de la Base 1 : Réservation du film
        movie.IsAvailable = false;
        try
        {
            await _catalogDb.SaveChangesAsync();
            _logger.LogInformation("Base 1 mise à jour : Film ID {MovieId} marqué comme indisponible.", movieId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du film dans la Base 1.");
            return new RentalResult { Success = false, Message = $"Erreur d'accès au catalogue : {ex.Message}" };
        }

        // 4. Modification de la Base 2 : Création de la location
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
            _logger.LogInformation("Base 2 mise à jour : Location enregistrée avec succès pour le client ID {CustomerId}.", customerId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur sur la Base 2 lors de la création de la location. Déclenchement de la compensation...");

            // 5. Compensation : On rétablit l'état de la Base 1 pour éviter l'incohérence inter-bases
            try
            {
                movie.IsAvailable = true;
                await _catalogDb.SaveChangesAsync();
                _logger.LogInformation("Compensation réussie : Le film ID {MovieId} a été remis à disponible.", movieId);
            }
            catch (Exception compEx)
            {
                _logger.LogCritical(compEx, "Échec critique de compensation pour le film ID {MovieId} !", movieId);
            }

            return new RentalResult
            {
                Success = false,
                Message = $"La location a échoué ({ex.Message}). L'état du film a été restauré par compensation."
            };
        }

        return new RentalResult
        {
            Success = true,
            Message = $"Le film '{movie.Name}' a été loué avec succès au client '{customer.Name}' !",
            Rental = rental
        };
    }
}
