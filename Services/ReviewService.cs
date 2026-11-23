using ASP_NET_Tp.Models;
using MongoDB.Driver;

namespace ASP_NET_Tp.Services;

public class ReviewService
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public ReviewService(IConfiguration configuration)
    {
        var connectionString = configuration["MongoDbSettings:ConnectionString"]
            ?? "mongodb://localhost:27017";
        var databaseName = configuration["MongoDbSettings:DatabaseName"]
            ?? "CinemaReviewsDb";
        var collectionName = configuration["MongoDbSettings:ReviewsCollectionName"]
            ?? "Reviews";

        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);
        _reviews = database.GetCollection<MovieReview>(collectionName);
    }

    public async Task<List<MovieReview>> GetByMovieIdAsync(int movieId) =>
        await _reviews.Find(r => r.MovieId == movieId)
                      .SortByDescending(r => r.CreatedAt)
                      .ToListAsync();

    public async Task CreateAsync(MovieReview review) =>
        await _reviews.InsertOneAsync(review);
}