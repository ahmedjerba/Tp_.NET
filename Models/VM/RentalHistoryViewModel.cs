namespace ASP_NET_Tp.Models.VM;

public class RentalHistoryViewModel
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;
    public bool MovieIsAvailable { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string MembershipName { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public DateTime RentedAt { get; set; }
}
