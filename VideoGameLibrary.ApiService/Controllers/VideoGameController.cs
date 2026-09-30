using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.ApiService.Services.Igdb;
using VideoGameLibrary.ApiService.Services.IGDB;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

[ApiController]
[Route("[controller]")]
public class VideoGameController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;
    private readonly IgdbClientService _igdbClient;
    private readonly ILogger<VideoGameController> _logger;

    public VideoGameController(
        VideoGamesLibraryContext context,
        IgdbClientService igdbClient,
        ILogger<VideoGameController> logger)
    {
        _context = context;
        _igdbClient = igdbClient;
        _logger = logger;
    }

    [HttpGet]
    // Response itself is still safe to cache - this endpoint no longer writes game
    // data anywhere. The lookup upsert below is a separate, idempotent side effect.
    [OutputCache(Duration = 300, VaryByQueryKeys = new[] { "*" })]
    public async Task<ActionResult<PagedResult<VideoGameDto>>> GetVideoGames(
        [FromQuery] GameQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var (rawGames, totalCount) = await _igdbClient.SearchGamesAsync(query, cancellationToken);

        // Best-effort local cache of genres/platforms/companies seen in this result set.
        // Never blocks the response - if IGDB is reachable but the DB write fails,
        // the caller still gets their results.
        try
        {
            await UpsertLookupsAsync(rawGames, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upsert IGDB lookup data.");
        }

        var dtos = rawGames.Select(MapToDto).ToList();

        return Ok(new PagedResult<VideoGameDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        });
    }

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

    [HttpGet("cover/{imageId}")]
    [OutputCache(Duration = 86400)] // cover art for a given image_id never changes
    public async Task<IActionResult> GetCoverImage(string imageId, CancellationToken cancellationToken)
    {
        var cached = await _context.CoverImages.FindAsync([imageId], cancellationToken);
        if (cached is not null)
        {
            return File(cached.Data, cached.ContentType);
        }

        var coverResult = await _igdbClient.GetCoverImageAsync(imageId, cancellationToken);
        if (coverResult is null)
        {
            return NotFound();
        }

        var (bytes, contentType) = coverResult.Value;

        try
        {
            _context.CoverImages.Add(new CoverImage { ImageId = imageId, Data = bytes, ContentType = contentType });
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent request cached the same image_id first - fine, we still have the bytes.
        }

        return File(bytes, contentType);
    }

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

    private async Task UpsertLookupsAsync(List<IgdbGameDto> rawGames, CancellationToken ct)
    {
        var genreIds = rawGames.SelectMany(g => g.Genres ?? []).Select(g => g.Id).Distinct().ToList();
        var platformIds = rawGames.SelectMany(g => g.Platforms ?? []).Select(p => p.Id).Distinct().ToList();
        var companies = rawGames
            .SelectMany(g => g.InvolvedCompanies ?? [])
            .Where(c => c.Company is not null)
            .DistinctBy(c => c.Company!.Id)
            .ToList();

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
            // A concurrent request inserted the same lookup row(s) first (unique index
            // collision on Name/IgdbId) - the data's there either way, safe to ignore.
        }
    }
}
