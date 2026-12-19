using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace ASP_NET_Tp.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // 3.2 OnModelCreating du catalogue
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = new List<Genre>();
        if (File.Exists(path))
        {
            genres = JsonSerializer.Deserialize<List<Genre>>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new List<Genre>();
        }
        else
        {
            genres = new List<Genre>
            {
                new Genre { Id = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"), Name = "Action" },
                new Genre { Id = Guid.Parse("79e6f638-d7e7-4f63-8365-f172cb925381"), Name = "Drame" },
                new Genre { Id = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"), Name = "Science-fiction" }
            };
        }
        modelBuilder.Entity<Genre>().HasData(genres);

        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", GenreId = action, IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true }
        );
    }
}
