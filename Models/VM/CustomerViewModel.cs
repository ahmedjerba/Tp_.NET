namespace ASP_NET_Tp.Models.VM;

public class CustomerViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string MembershipTypeName { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
}
