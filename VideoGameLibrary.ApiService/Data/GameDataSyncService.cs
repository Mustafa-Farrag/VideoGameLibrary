using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Services.IGDB;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Data;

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
        _logger.LogInformation("Starting database initialization and IGDB sync...");

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<VideoGamesLibraryContext>();
        var igdbClient = scope.ServiceProvider.GetRequiredService<IgdbClientService>();

        await context.Database.MigrateAsync(cancellationToken);

        // 1. Seed Genres
        var igdbGenres = await igdbClient.GetGenresAsync(cancellationToken);
        var existingGenreNames = await context.Genres.Select(g => g.Name).ToHashSetAsync(cancellationToken);

        var newGenres = igdbGenres
            .Where(g => !string.IsNullOrWhiteSpace(g.Name) && !existingGenreNames.Contains(g.Name))
            .Select(g => new Genre { Name = g.Name })
            .ToList();

        if (newGenres.Count > 0) context.Genres.AddRange(newGenres);

        // 2. Seed Platforms
        var igdbPlatforms = await igdbClient.GetPlatformsAsync(cancellationToken);
        var existingPlatformNames = await context.Platforms.Select(p => p.Name).ToHashSetAsync(cancellationToken);

        var newPlatforms = igdbPlatforms
            .Where(p => !string.IsNullOrWhiteSpace(p.Name) && !existingPlatformNames.Contains(p.Name))
            .Select(p => new Platform { Name = p.Name })
            .ToList();

        if (newPlatforms.Count > 0) context.Platforms.AddRange(newPlatforms);

        await context.SaveChangesAsync(cancellationToken);

        // 3. Seed Top Rated Video Games from IGDB
        if (!await context.VideoGames.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Seeding top rated games from IGDB...");
            var topGames = await igdbClient.GetTopRatedGamesAsync(500, cancellationToken);

            var dbGenres = await context.Genres.ToListAsync(cancellationToken);
            var dbPlatforms = await context.Platforms.ToListAsync(cancellationToken);

            foreach (var rawGame in topGames)
            {
                var matchedGenres = dbGenres
                    .Where(g => rawGame.Genres?.Any(ig => ig.Name == g.Name) ?? false)
                    .ToList();

                var matchedPlatforms = dbPlatforms
                    .Where(p => rawGame.Platforms?.Any(ip => ip.Name == p.Name) ?? false)
                    .ToList();

                DateOnly? releaseDate = rawGame.FirstReleaseDate.HasValue
                    ? DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(rawGame.FirstReleaseDate.Value).UtcDateTime)
                    : null;

                context.VideoGames.Add(new VideoGame
                {
                    Title = rawGame.Name,
                    Summary = rawGame.Summary ?? "No summary available",
                    Publisher = "Unknown",
                    Developer = "Unknown",
                    ReleaseDate = releaseDate,
                    MetacriticScore = rawGame.Rating.HasValue ? (byte)Math.Round(rawGame.Rating.Value) : null,
                    Genres = matchedGenres,
                    Platforms = matchedPlatforms
                });
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Database initialization complete.");
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));

        await Task.CompletedTask;
    }
}
