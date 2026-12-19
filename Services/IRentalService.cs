using ASP_NET_Tp.Models;
using ASP_NET_Tp.Models.VM;
using ASP_NET_Tp.ViewModels;

namespace ASP_NET_Tp.Services;

public interface IRentalService
{
    Task<RentalResult> RentMovieAsync(int movieId, int customerId);
    Task<RentalResult> ReturnMovieAsync(int rentalId);
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
    Task<List<CustomerRentalHistoryVm>> GetRentalHistoryAsync(int customerId);

    Task<List<Customer>> GetAllCustomersAsync();
    Task<List<RentalHistoryViewModel>> GetAllRentalsHistoryAsync();
    Task<(RentalHistoryViewModel? Rental, bool Forbidden)> GetRentalDetailsAsync(int rentalId, int? currentCustomerId, bool isAdmin);
}
