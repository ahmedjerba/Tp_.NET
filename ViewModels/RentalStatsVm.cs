namespace ASP_NET_Tp.ViewModels;

public class MostRentedMovieVm
{
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public int RentalCount { get; set; }
}

public class CustomerRentalHistoryVm
{
    public int RentalId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
}
