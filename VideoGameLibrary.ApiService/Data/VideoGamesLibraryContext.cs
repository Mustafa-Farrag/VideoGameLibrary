using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Data;

public class VideoGamesLibraryContext : DbContext
{
    public VideoGamesLibraryContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<VideoGame> VideoGames { get; set; }
    public DbSet<Genre> Genres { get; set; }
    public DbSet<Platform> Platforms { get; set; }

    public async Task<Genre> GetGenreByName(string name, CancellationToken cancellationToken)
    {
        return await Genres.SingleAsync(g => g.Name == name, cancellationToken);
    }
    public async Task<Platform> GetPlatformByName(string name, CancellationToken cancellationToken)
    {
        return await Platforms.SingleAsync(g => g.Name == name, cancellationToken);
    }
}
