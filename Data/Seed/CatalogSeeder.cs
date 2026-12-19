using System.Text.Json;
using ASP_NET_Tp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Data.Seed;

public static class CatalogSeeder
{
    private static readonly Guid ActionId = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
    private static readonly Guid DramaId = Guid.Parse("79e6f638-d7e7-4f63-8365-f172cb925381");
    private static readonly Guid SciFiId = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

    public static void SeedCatalog(this ModelBuilder modelBuilder)
    {
        var genres = LoadGenresFromJson();
        modelBuilder.Entity<Genre>().HasData(genres);

        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = SciFiId, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", GenreId = ActionId, IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = SciFiId, IsAvailable = true }
        );
    }

    private static List<Genre> LoadGenresFromJson()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        if (File.Exists(path))
        {
            var json = File.ReadAllText(path);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var genres = JsonSerializer.Deserialize<List<Genre>>(json, options);
            if (genres != null && genres.Count > 0)
                return genres;
        }

        return new List<Genre>
        {
            new Genre { Id = ActionId, Name = "Action" },
            new Genre { Id = DramaId, Name = "Drame" },
            new Genre { Id = SciFiId, Name = "Science-fiction" }
        };
    }
}
