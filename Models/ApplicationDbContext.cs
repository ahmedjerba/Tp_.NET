using Microsoft.EntityFrameworkCore;
using ASP_NET_Tp.Models; 

namespace ASP_NET_Tp.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // Déclaration des tables qui seront générées dans la base de données
        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<Genre> Genres => Set<Genre>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Genre>().HasData(
                new Genre { Id = 1, Name = "Action" },
                new Genre { Id = 2, Name = "Drame" },
                new Genre { Id = 3, Name = "Comédie" }
            );
            modelBuilder.Entity<Movie>().HasData(
                new Movie { Id = 1, Name = "Top Gun", GenreId = 1 },
                new Movie { Id = 2, Name = "Le parrain", GenreId = 2 },
                new Movie { Id = 3, Name = "Very Bad Trip", GenreId = 3 },
                new Movie{Id=4, Name="Fast & Furious 3", GenreId=1},
                new Movie{Id=5, Name="Fast & Furious 4", GenreId=1},
                new Movie{Id=6, Name="Fast & Furious 5", GenreId=1},
                new Movie{Id=7, Name="Fast & Furious 6", GenreId=1},
                new Movie{Id=8, Name="Fast & Furious 7", GenreId=1},
                new Movie{Id=9, Name="Fast & Furious 8", GenreId=1},
                new Movie{Id=10, Name="Fast & Furious 9", GenreId=1}
            );
        }
    }
}