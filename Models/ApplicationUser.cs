using Microsoft.AspNetCore.Identity;

namespace ASP_NET_Tp.Models;

public class ApplicationUser : IdentityUser
{
    public string City { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
}
