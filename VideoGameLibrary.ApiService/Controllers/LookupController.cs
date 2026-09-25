using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

// Serves the full genre/platform lists from the local lookup cache, for
// populating filter UI - not tied to any particular game query.
[ApiController]
[Route("lookup")]
public class LookupController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;

    public LookupController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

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
