using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Models;

namespace VideoGameLibrary.ApiService.Data;

/// <summary>
/// The Entity Framework Core (EF Core) database context for the VideoGameLibrary API service.
/// </summary>
/// <remarks>
/// In ASP.NET Core and EF Core, a <see cref="DbContext"/> manages the connection to the database
/// and acts as a bridge between C# classes (models) and physical database tables.
/// It provides querying capabilities via LINQ and tracks changes to save them with <c>SaveChangesAsync</c>.
/// </remarks>
public class VideoGamesLibraryContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of <see cref="VideoGamesLibraryContext"/> with configuration options
    /// such as the SQL Server connection string.
    /// </summary>
    /// <param name="options">Database configuration options provided by ASP.NET Core dependency injection.</param>
    public VideoGamesLibraryContext(DbContextOptions options) : base(options)
    {
    }

    /// <summary>
    /// Table containing synchronized video game genres (e.g., Action, RPG).
    /// </summary>
    public DbSet<Genre> Genres { get; set; }

    /// <summary>
    /// Table containing synchronized gaming platforms (e.g., PC, PlayStation 5, Xbox).
    /// </summary>
    public DbSet<Platform> Platforms { get; set; }

    /// <summary>
    /// Table containing synchronized video game publishers.
    /// </summary>
    public DbSet<Publisher> Publishers { get; set; }

    /// <summary>
    /// Table containing synchronized game development studios.
    /// </summary>
    public DbSet<Developer> Developers { get; set; }

    /// <summary>
    /// Table caching binary image data for game cover art to reduce external API traffic.
    /// </summary>
    public DbSet<CoverImage> CoverImages { get; set; }

    /// <summary>
    /// Table storing user game favorites (which user favorited which game).
    /// </summary>
    public DbSet<Favorite> Favorites { get; set; }

    /// <summary>
    /// Table storing user game ratings (scores from 1 to 100).
    /// </summary>
    public DbSet<Rating> Ratings { get; set; }

    /// <summary>
    /// Table storing user review comments for games.
    /// </summary>
    public DbSet<Comment> Comments { get; set; }

    /// <summary>
    /// Configures table schemas, composite primary keys, column constraints, and performance indexes
    /// using Fluent API before EF Core builds the database model.
    /// </summary>
    /// <param name="modelBuilder">The builder used to configure entity relationships and database mappings.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Enforce uniqueness on lookup names for clean display and deduplication
        modelBuilder.Entity<Genre>().HasIndex(g => g.Name).IsUnique();
        modelBuilder.Entity<Platform>().HasIndex(p => p.Name).IsUnique();
        modelBuilder.Entity<Publisher>().HasIndex(p => p.Name).IsUnique();
        modelBuilder.Entity<Developer>().HasIndex(d => d.Name).IsUnique();

        // Configure composite primary keys: a user can only have one favorite and one rating per game
        modelBuilder.Entity<Favorite>().HasKey(f => new { f.UserId, f.IgdbGameId });
        modelBuilder.Entity<Rating>().HasKey(r => new { r.UserId, r.IgdbGameId });

        // Speed up average score and rating count aggregations by indexing the game identifier
        modelBuilder.Entity<Rating>().HasIndex(r => r.IgdbGameId);

        // Configure Comment table constraints and ordering index
        modelBuilder.Entity<Comment>(e =>
        {
            // Match the standard ASP.NET Core Identity user ID maximum length
            e.Property(c => c.UserId).HasMaxLength(450);

            // Cap comment length to 1000 characters
            e.Property(c => c.Body).HasMaxLength(1000);

            // Composite index allowing fast retrieval of newest comments for any specific game
            e.HasIndex(c => new { c.IgdbGameId, c.CreatedAt });
        });
    }
}
