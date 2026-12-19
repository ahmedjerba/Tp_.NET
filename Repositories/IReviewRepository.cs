using ASP_NET_Tp.Models;

namespace ASP_NET_Tp.Repositories;

public interface IReviewRepository
{
    Task<List<MovieReview>> GetByMovieIdAsync(int movieId);
    Task<bool> CreateAsync(MovieReview review);
}
