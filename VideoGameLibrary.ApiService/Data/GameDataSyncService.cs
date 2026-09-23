using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.ApiService.Services.IGDB;

namespace VideoGameLibrary.ApiService.Data;

// Seeds the small, bulk-listable IGDB reference sets (genres, platforms) on startup.
// Publishers/Developers are NOT seeded here - IGDB has 100k+ companies, so those are
// upserted lazily by VideoGameController as games mentioning them are actually fetched.
public class GameDataSyncService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GameDataSyncService> _logger;

    public GameDataSyncService(IServiceProvider serviceProvider, ILogger<GameDataSyncService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting database initialization and IGDB lookup sync...");

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<VideoGamesLibraryContext>();
        var igdbClient = scope.ServiceProvider.GetRequiredService<IgdbClientService>();

        await context.Database.MigrateAsync(cancellationToken);

        // Genres
        var igdbGenres = await igdbClient.GetGenresAsync(cancellationToken);
        var existingGenreIds = await context.Genres.Select(g => g.IgdbId).ToHashSetAsync(cancellationToken);

        var newGenres = igdbGenres
            .Where(g => !string.IsNullOrWhiteSpace(g.Name) && !existingGenreIds.Contains(g.Id))
            .Select(g => new Genre { IgdbId = g.Id, Name = g.Name })
            .ToList();

        if (newGenres.Count > 0) context.Genres.AddRange(newGenres);

        // Platforms
        var igdbPlatforms = await igdbClient.GetPlatformsAsync(cancellationToken);
        var existingPlatformIds = await context.Platforms.Select(p => p.IgdbId).ToHashSetAsync(cancellationToken);

        var newPlatforms = igdbPlatforms
            .Where(p => !string.IsNullOrWhiteSpace(p.Name) && !existingPlatformIds.Contains(p.Id))
            .Select(p => new Platform { IgdbId = p.Id, Name = p.Name })
            .ToList();

        if (newPlatforms.Count > 0) context.Platforms.AddRange(newPlatforms);

        await context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Lookup sync complete: {GenreCount} genres, {PlatformCount} platforms.",
            newGenres.Count, newPlatforms.Count);

        await base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
}
