using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.ApiService.Services.Igdb;
using VideoGameLibrary.ApiService.Services.IGDB;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

/// <summary>
/// Main API controller for querying video games, viewing game details, batch queries, and serving cover art.
/// </summary>
/// <remarks>
/// Acts as an intelligent bridge between the client application and the external IGDB API:
/// <list type="bullet">
///   <item><description>Translates incoming <see cref="GameQueryParameters"/> into IGDB Apicalypse queries.</description></item>
///   <item><description>Synchronizes and "upserts" newly encountered genres, platforms, publishers, and developers into SQL Server.</description></item>
///   <item><description>Caches binary cover art locally so images load instantly without repeatedly hitting IGDB CDN.</description></item>
///   <item><description>Uses ASP.NET Core Output Caching to serve repeated searches and details from cache.</description></item>
/// </list>
/// </remarks>
[ApiController]
[Route("[controller]")]
public class VideoGameController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;
    private readonly IgdbClientService _igdbClient;
    private readonly ILogger<VideoGameController> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="VideoGameController"/>.
    /// </summary>
    /// <param name="context">Database context for local lookups and cover image caching.</param>
    /// <param name="igdbClient">Service for communicating with the external IGDB API.</param>
    /// <param name="logger">Logger for capturing diagnostic messages and warnings.</param>
    public VideoGameController(
        VideoGamesLibraryContext context,
        IgdbClientService igdbClient,
        ILogger<VideoGameController> logger)
    {
        _context = context;
        _igdbClient = igdbClient;
        _logger = logger;
    }

    /// <summary>
    /// Searches and filters video games based on query parameters such as keyword, genre, platform, date range, and sorting.
    /// </summary>
    /// <param name="query">Filtering, sorting, and pagination options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A paginated list of video game DTOs.</returns>
    [HttpGet]
    [OutputCache(Duration = 300, VaryByQueryKeys = new[] { "*" })]
    public async Task<ActionResult<PagedResult<VideoGameDto>>> GetVideoGames(
        [FromQuery] GameQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        // Query IGDB for games and total count matching criteria
        var (rawGames, totalCount) = await _igdbClient.SearchGamesAsync(query, cancellationToken);

        // Opportunistically save new genres, platforms, and companies discovered in the results
        try
        {
            await UpsertLookupsAsync(rawGames, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upsert IGDB lookup data.");
        }

        // Transform raw IGDB responses into clean DTOs for the client
        var dtos = rawGames.Select(MapToDto).ToList();

        return Ok(new PagedResult<VideoGameDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        });
    }

    /// <summary>
    /// Gets full details for a single video game by its ID.
    /// </summary>
    /// <param name="id">The IGDB game identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Game details DTO, or HTTP 404 Not Found if missing.</returns>
    [HttpGet("{id:long}")]
    [OutputCache(Duration = 300, VaryByQueryKeys = new[] { "id" })]
    public async Task<ActionResult<VideoGameDto>> GetVideoGameById(long id, CancellationToken cancellationToken = default)
    {
        var rawGame = await _igdbClient.GetGameByIdAsync(id, cancellationToken);
        if (rawGame is null)
        {
            return NotFound();
        }

        try
        {
            await UpsertLookupsAsync(new List<IgdbGameDto> { rawGame }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upsert IGDB lookup data for game {GameId}.", id);
        }

        var dto = MapToDto(rawGame);
        return Ok(dto);
    }

    /// <summary>
    /// Retrieves game details for a batch of multiple game IDs in a single call.
    /// Used by the frontend to efficiently load favorites without sending dozens of individual HTTP requests.
    /// </summary>
    /// <param name="ids">List of IGDB game IDs.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of video game DTOs.</returns>
    [HttpGet("batch")]
    public async Task<ActionResult<List<VideoGameDto>>> GetVideoGamesBatch(
        [FromQuery] List<long> ids, CancellationToken cancellationToken = default)
    {
        var rawGames = await _igdbClient.GetGamesByIdsAsync(ids, cancellationToken);

        try
        {
            await UpsertLookupsAsync(rawGames, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upsert IGDB lookup data for a game batch.");
        }

        return Ok(rawGames.Select(MapToDto).ToList());
    }

    /// <summary>
    /// Retrieves cover image binary bytes for a game, checking the local SQL database cache first
    /// before falling back to downloading from the IGDB CDN.
    /// </summary>
    /// <param name="imageId">The alphanumeric image ID from IGDB (e.g., "co2lbd").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The image binary file with appropriate MIME Content-Type, or HTTP 404 Not Found.</returns>
    [HttpGet("cover/{imageId}")]
    [OutputCache(Duration = 86400)]
    public async Task<IActionResult> GetCoverImage(string imageId, CancellationToken cancellationToken)
    {
        // 1. Check local database cache first
        var cached = await _context.CoverImages.FindAsync([imageId], cancellationToken);
        if (cached is not null)
        {
            return File(cached.Data, cached.ContentType);
        }

        // 2. Fall back to downloading from IGDB CDN
        var coverResult = await _igdbClient.GetCoverImageAsync(imageId, cancellationToken);
        if (coverResult is null)
        {
            return NotFound();
        }

        var (bytes, contentType) = coverResult.Value;

        // 3. Persist downloaded image bytes into local database cache for future requests
        try
        {
            _context.CoverImages.Add(new CoverImage { ImageId = imageId, Data = bytes, ContentType = contentType });
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another concurrent request cached the same image first; safe to ignore
        }

        return File(bytes, contentType);
    }

    /// <summary>
    /// Maps a raw IGDB response object to our application's clean <see cref="VideoGameDto"/>.
    /// </summary>
    private static VideoGameDto MapToDto(IgdbGameDto raw)
    {
        var publisher = raw.InvolvedCompanies?.FirstOrDefault(c => c.Publisher)?.Company?.Name;
        var developer = raw.InvolvedCompanies?.FirstOrDefault(c => c.Developer)?.Company?.Name;

        DateOnly? releaseDate = raw.FirstReleaseDate.HasValue
            ? DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(raw.FirstReleaseDate.Value).UtcDateTime)
            : null;

        return new VideoGameDto
        {
            Id = raw.Id,
            Title = raw.Name,
            CoverImageId = raw.Cover?.ImageId,
            Summary = raw.Summary ?? "No summary available",
            Publisher = publisher ?? "Unknown",
            Developer = developer ?? "Unknown",
            ReleaseDate = releaseDate,
            Rating = raw.Rating.HasValue ? (int)Math.Round(raw.Rating.Value) : null,
            Genres = raw.Genres?.Select(g => new LookupItemDto(g.Id, g.Name)).ToList() ?? [],
            Platforms = raw.Platforms?.Select(p => new LookupItemDto(p.Id, p.Name)).ToList() ?? []
        };
    }

    /// <summary>
    /// Inspects games received from IGDB and inserts any new genres, platforms, publishers,
    /// and developers into local SQL Server tables if they aren't already present.
    /// </summary>
    private async Task UpsertLookupsAsync(List<IgdbGameDto> rawGames, CancellationToken ct)
    {
        var genreIds = rawGames.SelectMany(g => g.Genres ?? []).Select(g => g.Id).Distinct().ToList();
        var platformIds = rawGames.SelectMany(g => g.Platforms ?? []).Select(p => p.Id).Distinct().ToList();
        var companies = rawGames
            .SelectMany(g => g.InvolvedCompanies ?? [])
            .Where(c => c.Company is not null)
            .DistinctBy(c => c.Company!.Id)
            .ToList();

        // 1. Sync genres
        var existingGenreIds = await _context.Genres
            .Where(g => genreIds.Contains(g.IgdbId))
            .Select(g => g.IgdbId)
            .ToHashSetAsync(ct);

        foreach (var g in rawGames.SelectMany(rg => rg.Genres ?? []).DistinctBy(g => g.Id))
        {
            if (existingGenreIds.Add(g.Id) && !string.IsNullOrWhiteSpace(g.Name))
            {
                _context.Genres.Add(new Genre { IgdbId = g.Id, Name = g.Name });
            }
        }

        // 2. Sync platforms
        var existingPlatformIds = await _context.Platforms
            .Where(p => platformIds.Contains(p.IgdbId))
            .Select(p => p.IgdbId)
            .ToHashSetAsync(ct);

        foreach (var p in rawGames.SelectMany(rg => rg.Platforms ?? []).DistinctBy(p => p.Id))
        {
            if (existingPlatformIds.Add(p.Id) && !string.IsNullOrWhiteSpace(p.Name))
            {
                _context.Platforms.Add(new Platform { IgdbId = p.Id, Name = p.Name });
            }
        }

        // 3. Sync publishers and developers
        var companyIds = companies.Select(c => c.Company!.Id).ToList();

        var existingPublisherIds = await _context.Publishers
            .Where(p => companyIds.Contains(p.IgdbId))
            .Select(p => p.IgdbId)
            .ToHashSetAsync(ct);

        var existingDeveloperIds = await _context.Developers
            .Where(d => companyIds.Contains(d.IgdbId))
            .Select(d => d.IgdbId)
            .ToHashSetAsync(ct);

        foreach (var c in companies)
        {
            if (string.IsNullOrWhiteSpace(c.Company!.Name)) continue;

            if (c.Publisher && existingPublisherIds.Add(c.Company.Id))
            {
                _context.Publishers.Add(new Publisher { IgdbId = c.Company.Id, Name = c.Company.Name });
            }

            if (c.Developer && existingDeveloperIds.Add(c.Company.Id))
            {
                _context.Developers.Add(new Developer { IgdbId = c.Company.Id, Name = c.Company.Name });
            }
        }

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Concurrent inserts collision on unique constraint - data exists either way, safe to ignore
        }
    }
}
