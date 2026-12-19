using System.ComponentModel.DataAnnotations;

namespace ASP_NET_Tp.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom du film doit comporter entre 2 et 100 caractÃ¨res.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le genre est obligatoire.")]
    public Guid GenreId { get; set; }

    public Genre? Genre { get; set; }

    [ConcurrencyCheck]
    public bool IsAvailable { get; set; } = true;
}
