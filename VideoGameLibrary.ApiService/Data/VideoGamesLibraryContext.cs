using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Models;

namespace VideoGameLibrary.ApiService.Data;

// DB is a local cache of IGDB lookup data only (Genres, Platforms, Publishers, Developers).
// Game data itself is fetched live from IGDB on every query - see VideoGameController.
public class VideoGamesLibraryContext : DbContext
{
    public VideoGamesLibraryContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Genre> Genres { get; set; }
    public DbSet<Platform> Platforms { get; set; }
    public DbSet<Publisher> Publishers { get; set; }
    public DbSet<Developer> Developers { get; set; }
    public DbSet<CoverImage> CoverImages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Names are looked up for display; IgdbId (the PK) is what game results join against.
        modelBuilder.Entity<Genre>().HasIndex(g => g.Name).IsUnique();
        modelBuilder.Entity<Platform>().HasIndex(p => p.Name).IsUnique();
        modelBuilder.Entity<Publisher>().HasIndex(p => p.Name).IsUnique();
        modelBuilder.Entity<Developer>().HasIndex(d => d.Name).IsUnique();
    }
}
