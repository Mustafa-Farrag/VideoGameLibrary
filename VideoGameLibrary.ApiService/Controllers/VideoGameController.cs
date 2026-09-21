using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Services.IGDB;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

[ApiController]
[Route("[controller]")]
public class VideoGameController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;
    private readonly IgdbClientService _igdbClient;

    public VideoGameController(VideoGamesLibraryContext context, IgdbClientService igdbClient)
    {
        _context = context;
        _igdbClient = igdbClient;
    }

    [HttpGet]
    // Automatically caches HTTP 200 responses in Redis for 5 minutes.
    // VaryByQueryKeys = ["*"] ensures every unique search/page combination gets its own cached response.
    [OutputCache(Duration = 300, VaryByQueryKeys = new[] { "*" })]
    public async Task<ActionResult<PagedResult<VideoGameDto>>> GetVideoGames(
        [FromQuery] GameQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        // STEP 1: Query Local DB
        var dbQuery = _context.VideoGames
            .Include(g => g.Genres)
            .Include(g => g.Platforms)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            dbQuery = dbQuery.Where(g => g.Title.Contains(query.SearchTerm));
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        // STEP 2: Fallback to IGDB if Local DB has 0 results for a search term
        if (totalCount == 0 && !string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            await FetchAndImportFromIgdbAsync(query.SearchTerm, cancellationToken);

            // Re-query DB after IGDB import
            dbQuery = _context.VideoGames
                .Include(g => g.Genres)
                .Include(g => g.Platforms)
                .AsNoTracking()
                .Where(g => g.Title.Contains(query.SearchTerm));

            totalCount = await dbQuery.CountAsync(cancellationToken);
        }

        // STEP 3: Apply Sorting
        dbQuery = query.SortBy?.ToLower() switch
        {
            "score" => query.SortDescending
                ? dbQuery.OrderByDescending(g => g.MetacriticScore)
                : dbQuery.OrderBy(g => g.MetacriticScore),
            "date" => query.SortDescending
                ? dbQuery.OrderByDescending(g => g.ReleaseDate)
                : dbQuery.OrderBy(g => g.ReleaseDate),
            "name" => query.SortDescending
                ? dbQuery.OrderByDescending(g => g.Title)
                : dbQuery.OrderBy(g => g.Title),
            _ => dbQuery.OrderByDescending(g => g.Id)
        };

        // STEP 4: Apply Pagination
        var games = await dbQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = games.Select(g => new VideoGameDto(g)).ToList();

        return Ok(new PagedResult<VideoGameDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        });
    }

    private async Task FetchAndImportFromIgdbAsync(string title, CancellationToken ct)
    {
        var externalGames = await _igdbClient.SearchGamesAsync(title, limit: 10, ct);
        if (externalGames.Count == 0) return;

        var dbGenres = await _context.Genres.ToListAsync(ct);
        var dbPlatforms = await _context.Platforms.ToListAsync(ct);

        foreach (var rawGame in externalGames)
        {
            if (await _context.VideoGames.AnyAsync(g => g.Title == rawGame.Name, ct))
                continue;

            var matchedGenres = dbGenres
                .Where(g => rawGame.Genres?.Any(ig => ig.Name == g.Name) ?? false)
                .ToList();

            var matchedPlatforms = dbPlatforms
                .Where(p => rawGame.Platforms?.Any(ip => ip.Name == p.Name) ?? false)
                .ToList();

            DateOnly? releaseDate = rawGame.FirstReleaseDate.HasValue
                ? DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(rawGame.FirstReleaseDate.Value).UtcDateTime)
                : null;

            _context.VideoGames.Add(new VideoGame
            {
                Title = rawGame.Name,
                Summary = rawGame.Summary ?? "No summary available",
                Publisher = "Unknown",
                Developer = "Unknown",
                ReleaseDate = releaseDate,
                MetacriticScore = rawGame.Rating.HasValue ? (byte) Math.Round(rawGame.Rating.Value) : null,
                Genres = matchedGenres,
                Platforms = matchedPlatforms
            });
        }

        await _context.SaveChangesAsync(ct);
    }
}