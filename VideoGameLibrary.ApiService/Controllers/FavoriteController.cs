using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;

namespace VideoGameLibrary.ApiService.Controllers;

/// <summary>
/// API controller handling user bookmarks / favorite games.
/// </summary>
/// <remarks>
/// This controller provides endpoints to retrieve a user's favorited game IDs, check if a game is favorited,
/// add a game to favorites, and remove a game from favorites.
/// The user's identity is passed via the <c>X-User-Id</c> HTTP header.
/// </remarks>
[ApiController]
[Route("favorite")]
public class FavoriteController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;

    /// <summary>
    /// Initializes a new instance of <see cref="FavoriteController"/>.
    /// </summary>
    /// <param name="context">The database context for accessing user favorites.</param>
    public FavoriteController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Extracts the caller's unique user ID from the custom HTTP header <c>X-User-Id</c>.
    /// </summary>
    /// <param name="userId">Outputs the user ID string if found.</param>
    /// <returns><c>true</c> if a non-empty user ID header was provided; otherwise <c>false</c>.</returns>
    private bool TryGetUserId(out string userId)
    {
        userId = Request.Headers["X-User-Id"].ToString();
        return !string.IsNullOrWhiteSpace(userId);
    }

    /// <summary>
    /// Retrieves all IGDB game IDs favorited by the currently logged-in user, newest favorites first.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of game IDs, or HTTP 401 Unauthorized if the user is not identified.</returns>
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

    /// <summary>
    /// Checks whether a specific video game is in the current user's favorites list.
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if favorited, otherwise <c>false</c>.</returns>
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

    /// <summary>
    /// Adds a game to the current user's favorites.
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game to bookmark.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK on success, or HTTP 401 Unauthorized.</returns>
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
                // In case of a race condition where the user clicked twice rapidly, the second insert safely no-ops
            }
        }

        return Ok();
    }

    /// <summary>
    /// Removes a game from the current user's favorites list.
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game to remove.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK.</returns>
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
