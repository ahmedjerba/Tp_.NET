using ASP_NET_Tp.Models;
using MongoDB.Driver;

namespace ASP_NET_Tp.Services;

public class ReviewService
{
    private readonly IMongoCollection<MovieReview>? _reviews;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(IConfiguration configuration, ILogger<ReviewService> logger)
    {
        _logger = logger;
        try
        {
            var connectionString = configuration["MongoDbSettings:ConnectionString"]
                ?? "mongodb://localhost:27017";
            var databaseName = configuration["MongoDbSettings:DatabaseName"]
                ?? "CinemaReviewsDb";
            var collectionName = configuration["MongoDbSettings:ReviewsCollectionName"]
                ?? "Reviews";

            var settings = MongoClientSettings.FromConnectionString(connectionString);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(2);
            var client = new MongoClient(settings);
            var database = client.GetDatabase(databaseName);
            _reviews = database.GetCollection<MovieReview>(collectionName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible d'initialiser le client MongoDB.");
        }
        }

    public async Task<List<MovieReview>> GetByMovieIdAsync(int movieId)
    {
        if (_reviews == null) return new List<MovieReview>();
        try
        {
            return await _reviews.Find(r => r.MovieId == movieId)
                                 .SortByDescending(r => r.CreatedAt)
                                 .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MongoDB indisponible lors de la rÃ©cupÃ©ration des avis.");
            return new List<MovieReview>();
        }
    }

    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var reviews = await GetByMovieIdAsync(movieId);
        return reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 0.0;
    }

    public async Task<bool> CreateAsync(MovieReview review)
    {
        if (_reviews == null) return false;
        try
        {
            await _reviews.InsertOneAsync(review);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MongoDB indisponible lors de l'insertion de l'avis.");
            return false;
        }
    }
}
