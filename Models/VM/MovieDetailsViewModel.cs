using Microsoft.AspNetCore.Mvc.Rendering;

namespace ASP_NET_Tp.Models.VM;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<MovieReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public List<SelectListItem> Customers { get; set; } = new();
    public string? StatusMessage { get; set; }
    public bool IsError { get; set; }
}
