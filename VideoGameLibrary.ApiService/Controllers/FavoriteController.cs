using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;

namespace VideoGameLibrary.ApiService.Controllers;

// ApiService isn't externally exposed (only reachable from Web via Aspire
// service discovery), so it has no auth of its own - it trusts the X-User-Id
// header Web attaches after validating the user against its own Identity
// cookie. That's a reasonable simplification for this internal-only trust
// boundary; it would NOT be appropriate across a real public network hop
// (the correct version there is a signed token Web issues and this service
// validates).
[ApiController]
[Route("favorite")]
public class FavoriteController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;

    public FavoriteController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    private bool TryGetUserId(out string userId)
    {
        userId = Request.Headers["X-User-Id"].ToString();
        return !string.IsNullOrWhiteSpace(userId);
    }

    [HttpGet]
    public async Task<ActionResult<List<long>>> GetFavorites(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var favoriteIds = await _context.Favorites
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.IgdbGameId)
            .ToListAsync(cancellationToken);

        return Ok(favoriteIds);
    }

    [HttpGet("{gameId:long}")]
    public async Task<ActionResult<bool>> IsFavorite(long gameId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Ok(false);
        }

        var exists = await _context.Favorites.AnyAsync(f => f.UserId == userId && f.IgdbGameId == gameId, cancellationToken);
        return Ok(exists);
    }

    [HttpPost("{gameId:long}")]
    public async Task<IActionResult> AddFavorite(long gameId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var exists = await _context.Favorites.AnyAsync(f => f.UserId == userId && f.IgdbGameId == gameId, cancellationToken);
        if (!exists)
        {
            _context.Favorites.Add(new Favorite { UserId = userId, IgdbGameId = gameId });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Concurrent duplicate add - already favorited, fine.
            }
        }

        return Ok();
    }

    [HttpDelete("{gameId:long}")]
    public async Task<IActionResult> RemoveFavorite(long gameId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var favorite = await _context.Favorites.FindAsync([userId, gameId], cancellationToken);
        if (favorite is not null)
        {
            _context.Favorites.Remove(favorite);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Ok();
    }
}
