using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

/// <summary>
/// API controller handling community scores and ratings for video games.
/// </summary>
/// <remarks>
/// Supports calculating the average rating, counting total votes, computing score breakdown buckets
/// (e.g., 81-100, 61-80, etc.), and allowing authenticated users to submit or clear their personal score.
/// </remarks>
[ApiController]
[Route("rating")]
public class RatingController : ControllerBase
{
    private const int MinScore = 1;
    private const int MaxScore = 100;

    private readonly VideoGamesLibraryContext _context;

    /// <summary>
    /// Initializes a new instance of <see cref="RatingController"/>.
    /// </summary>
    /// <param name="context">The database context for managing ratings.</param>
    public RatingController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Extracts the caller's unique user ID from the <c>X-User-Id</c> header.
    /// </summary>
    private bool TryGetUserId(out string userId)
    {
        userId = Request.Headers["X-User-Id"].ToString();
        return !string.IsNullOrWhiteSpace(userId);
    }

    /// <summary>
    /// Retrieves the community rating summary for a specific game, including the average score,
    /// total votes, score distribution histogram, and the current user's rating (if logged in).
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A <see cref="RatingSummaryDto"/> containing aggregated score metrics.</returns>
    [HttpGet("{gameId:long}")]
    public async Task<ActionResult<RatingSummaryDto>> GetSummary(long gameId, CancellationToken cancellationToken)
    {
        // Fetch all scores for this game from the database
        var scores = await _context.Ratings
            .Where(r => r.IgdbGameId == gameId)
            .Select(r => r.Score)
            .ToListAsync(cancellationToken);

        var count = scores.Count;
        double? average = count == 0 ? null : scores.Average();

        // Categorize ratings into 5 standard score buckets for the visual histogram
        var distribution = new List<RatingBucketDto>
        {
            new("81-100", scores.Count(s => s >= 81)),
            new("61-80", scores.Count(s => s is >= 61 and <= 80)),
            new("41-60", scores.Count(s => s is >= 41 and <= 60)),
            new("21-40", scores.Count(s => s is >= 21 and <= 40)),
            new("1-20", scores.Count(s => s <= 20)),
        };

        // If the request came from an authenticated user, look up their own rating for this game
        int? myScore = null;
        if (TryGetUserId(out var userId))
        {
            myScore = await _context.Ratings
                .Where(r => r.IgdbGameId == gameId && r.UserId == userId)
                .Select(r => (int?)r.Score)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return Ok(new RatingSummaryDto(average, count, myScore, distribution));
    }

    /// <summary>
    /// Submits or updates a rating for a game by the authenticated user (upsert operation).
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game being rated.</param>
    /// <param name="request">Contains the numeric score (1 to 100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK on success, HTTP 400 Bad Request if score is out of range, or HTTP 401 Unauthorized.</returns>
    [HttpPut("{gameId:long}")]
    public async Task<IActionResult> SetRating(long gameId, [FromBody] SetRatingRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (request.Score < MinScore || request.Score > MaxScore)
        {
            return BadRequest($"Score must be between {MinScore} and {MaxScore}.");
        }

        // Retry loop to handle concurrent upsert collisions smoothly
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var existing = await _context.Ratings.FindAsync([userId, gameId], cancellationToken);

            if (existing is null)
            {
                _context.Ratings.Add(new Rating { UserId = userId, IgdbGameId = gameId, Score = request.Score });
            }
            else
            {
                existing.Score = request.Score;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return Ok();
            }
            catch (DbUpdateException) when (attempt == 0)
            {
                // Clear the EF Core change tracker cache and retry once if another thread inserted first
                _context.ChangeTracker.Clear();
            }
        }

        return Ok();
    }

    /// <summary>
    /// Clears and deletes the current user's rating for a specific game.
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK.</returns>
    [HttpDelete("{gameId:long}")]
    public async Task<IActionResult> ClearRating(long gameId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var existing = await _context.Ratings.FindAsync([userId, gameId], cancellationToken);
        if (existing is not null)
        {
            _context.Ratings.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Ok();
    }
}
