using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.ApiService.Services.IGDB;

namespace VideoGameLibrary.ApiService.Data;

/// <summary>
/// A background worker service that runs automatically when the API starts up
/// to ensure the database schema is up-to-date and populated with lookup data from IGDB.
/// </summary>
/// <remarks>
/// In ASP.NET Core, a <see cref="BackgroundService"/> runs in the background of the application lifecycle.
/// Here, it performs two main startup duties:
/// 1. Applies any pending Entity Framework database migrations (<c>Database.MigrateAsync</c>).
/// 2. Fetches foundational genres and platforms from the IGDB API and saves them into SQL Server
///    so that user filter dropdowns work immediately.
/// </remarks>
public class GameDataSyncService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GameDataSyncService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="GameDataSyncService"/>.
    /// </summary>
    /// <param name="serviceProvider">Allows resolving scoped services (like DbContext) inside background workers.</param>
    /// <param name="logger">Used to log operational messages and errors to the console/telemetry.</param>
    public GameDataSyncService(IServiceProvider serviceProvider, ILogger<GameDataSyncService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Triggered when the web application host has started.
    /// Runs migration and synchronization before normal traffic begins.
    /// </summary>
    /// <param name="cancellationToken">A token that signals if startup is cancelled.</param>
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting database initialization and IGDB lookup sync...");

        // Background services run as singletons, while DbContext is scoped per-request.
        // Creating an explicit IServiceScope allows safely resolving scoped database contexts.
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<VideoGamesLibraryContext>();
        var igdbClient = scope.ServiceProvider.GetRequiredService<IgdbClientService>();

        // Automatically create or update database tables according to EF Core migration history
        await context.Database.MigrateAsync(cancellationToken);

        // Fetch genres from the IGDB API
        var igdbGenres = await igdbClient.GetGenresAsync(cancellationToken);
        var existingGenreIds = await context.Genres.Select(g => g.IgdbId).ToHashSetAsync(cancellationToken);

        // Only insert genres that don't already exist in our local database
        var newGenres = igdbGenres
            .Where(g => !string.IsNullOrWhiteSpace(g.Name) && !existingGenreIds.Contains(g.Id))
            .Select(g => new Genre { IgdbId = g.Id, Name = g.Name })
            .ToList();

        if (newGenres.Count > 0) context.Genres.AddRange(newGenres);

        // Fetch platforms from the IGDB API
        var igdbPlatforms = await igdbClient.GetPlatformsAsync(cancellationToken);
        var existingPlatformIds = await context.Platforms.Select(p => p.IgdbId).ToHashSetAsync(cancellationToken);

        // Only insert platforms that don't already exist in our local database
        var newPlatforms = igdbPlatforms
            .Where(p => !string.IsNullOrWhiteSpace(p.Name) && !existingPlatformIds.Contains(p.Id))
            .Select(p => new Platform { IgdbId = p.Id, Name = p.Name })
            .ToList();

        if (newPlatforms.Count > 0) context.Platforms.AddRange(newPlatforms);

        // Save all newly added genres and platforms to the database
        await context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Lookup sync complete: {GenreCount} genres, {PlatformCount} platforms.",
            newGenres.Count, newPlatforms.Count);

        await base.StartAsync(cancellationToken);
    }

    /// <summary>
    /// The ongoing execution loop for background work.
    /// Since this service only needs to run once at startup, this method completes immediately.
    /// </summary>
    /// <param name="stoppingToken">Triggered when the host application is shutting down.</param>
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
}
