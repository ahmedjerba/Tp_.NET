using System.ComponentModel.DataAnnotations;

namespace ASP_NET_Tp.Models;

public class MembershipType
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    public int DiscountPercent { get; set; }

    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
