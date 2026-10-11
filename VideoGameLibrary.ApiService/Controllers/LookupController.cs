using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

/// <summary>
/// API controller providing lookup tables for game filter dropdowns (genres and platforms).
/// </summary>
/// <remarks>
/// These lookup endpoints are accessed by the frontend to populate genre and platform filter options.
/// Results are cached for 1 hour using ASP.NET Core Output Caching to minimize database load.
/// </remarks>
[ApiController]
[Route("lookup")]
public class LookupController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;

    /// <summary>
    /// Initializes a new instance of <see cref="LookupController"/>.
    /// </summary>
    /// <param name="context">The database context for accessing stored lookups.</param>
    public LookupController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Gets all available game genres in alphabetical order.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of genres with their ID and name.</returns>
    [HttpGet("genres")]
    [OutputCache(Duration = 3600)]
    public async Task<ActionResult<List<LookupItemDto>>> GetGenres(CancellationToken cancellationToken)
    {
        var genres = await _context.Genres
            .OrderBy(g => g.Name)
            .Select(g => new LookupItemDto(g.IgdbId, g.Name))
            .ToListAsync(cancellationToken);

        return Ok(genres);
    }

    /// <summary>
    /// Gets all available gaming platforms in alphabetical order.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of platforms with their ID and name.</returns>
    [HttpGet("platforms")]
    [OutputCache(Duration = 3600)]
    public async Task<ActionResult<List<LookupItemDto>>> GetPlatforms(CancellationToken cancellationToken)
    {
        var platforms = await _context.Platforms
            .OrderBy(p => p.Name)
            .Select(p => new LookupItemDto(p.IgdbId, p.Name))
            .ToListAsync(cancellationToken);

        return Ok(platforms);
    }
}
