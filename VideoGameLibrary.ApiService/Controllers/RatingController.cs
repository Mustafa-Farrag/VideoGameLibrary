using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

// Same trust model as FavoriteController: ApiService is internal-only, so it
// trusts the X-User-Id header Web attaches after validating the Identity cookie.
// Not output-cached - the response includes the caller's own score.
[ApiController]
[Route("rating")]
public class RatingController : ControllerBase
{
    private const int MinScore = 1;
    private const int MaxScore = 100;

    private readonly VideoGamesLibraryContext _context;

    public RatingController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    private bool TryGetUserId(out string userId)
    {
        userId = Request.Headers["X-User-Id"].ToString();
        return !string.IsNullOrWhiteSpace(userId);
    }

    [HttpGet("{gameId:long}")]
    public async Task<ActionResult<RatingSummaryDto>> GetSummary(long gameId, CancellationToken cancellationToken)
    {
        // Fetched once and bucketed in memory - counts here are small enough (a
        // hobby project's per-game rating volume) that this beats three separate
        // round trips or a fragile EF-to-SQL CASE translation for the buckets.
        var scores = await _context.Ratings
            .Where(r => r.IgdbGameId == gameId)
            .Select(r => r.Score)
            .ToListAsync(cancellationToken);

        var count = scores.Count;
        double? average = count == 0 ? null : scores.Average();

        var distribution = new List<RatingBucketDto>
        {
            new("81-100", scores.Count(s => s >= 81)),
            new("61-80", scores.Count(s => s is >= 61 and <= 80)),
            new("41-60", scores.Count(s => s is >= 41 and <= 60)),
            new("21-40", scores.Count(s => s is >= 21 and <= 40)),
            new("1-20", scores.Count(s => s <= 20)),
        };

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

        // Two attempts: if a concurrent request inserts the same (user, game) row
        // between our lookup and our insert, the second pass finds it and updates.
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
                _context.ChangeTracker.Clear();
            }
        }

        return Ok();
    }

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
