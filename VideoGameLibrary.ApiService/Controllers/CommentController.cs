using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

/// <summary>
/// API controller handling user comments and reviews for video games.
/// </summary>
/// <remarks>
/// Provides full CRUD (Create, Read, Update, Delete) endpoints for comments:
/// <list type="bullet">
///   <item><description>Paged listing of comments for a specific game, including author scores and ownership flags.</description></item>
///   <item><description>Posting new comments (validated up to 1,000 characters).</description></item>
///   <item><description>Editing existing comments (author authorization enforced).</description></item>
///   <item><description>Deleting comments (author authorization enforced).</description></item>
/// </list>
/// </remarks>
[ApiController]
[Route("comment")]
public class CommentController : ControllerBase
{
    private const int MaxBodyLength = 1000;
    private const int MaxPageSize = 50;

    private readonly VideoGamesLibraryContext _context;

    /// <summary>
    /// Initializes a new instance of <see cref="CommentController"/>.
    /// </summary>
    /// <param name="context">The database context used for querying and persisting comments.</param>
    public CommentController(VideoGamesLibraryContext context)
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
    /// Gets a paginated list of comments for a specific video game, ordered newest first.
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game.</param>
    /// <param name="page">The 1-based page number (defaults to 1).</param>
    /// <param name="pageSize">The number of comments per page (defaults to 10, capped at 50).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A paged result of comment DTOs.</returns>
    [HttpGet("game/{gameId:long}")]
    public async Task<ActionResult<PagedResult<CommentDto>>> GetComments(
        long gameId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        TryGetUserId(out var callerId);

        var gameComments = _context.Comments.Where(c => c.IgdbGameId == gameId);
        var totalCount = await gameComments.CountAsync(cancellationToken);

        // Fetch comments ordered newest first, mapping each comment to CommentDto
        var items = await gameComments
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CommentDto(
                c.Id,
                c.UserId,
                c.Body,
                c.CreatedAt,
                c.EditedAt,
                // Subquery to include what score (if any) the author gave this game
                _context.Ratings
                    .Where(r => r.IgdbGameId == c.IgdbGameId && r.UserId == c.UserId)
                    .Select(r => (int?)r.Score)
                    .FirstOrDefault(),
                // Mark if this comment belongs to the currently active user
                c.UserId == callerId))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<CommentDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        });
    }

    /// <summary>
    /// Adds a new comment on a specific video game.
    /// </summary>
    /// <param name="gameId">The IGDB ID of the video game.</param>
    /// <param name="request">Contains the comment body text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK on success, HTTP 400 on invalid input, or HTTP 401 Unauthorized.</returns>
    [HttpPost("game/{gameId:long}")]
    public async Task<IActionResult> AddComment(long gameId, [FromBody] SetCommentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var body = request.Body.Trim();
        if (body.Length == 0)
        {
            return BadRequest("Comment can't be empty.");
        }

        if (body.Length > MaxBodyLength)
        {
            return BadRequest($"Comment can't be longer than {MaxBodyLength} characters.");
        }

        _context.Comments.Add(new Comment { UserId = userId, IgdbGameId = gameId, Body = body });
        await _context.SaveChangesAsync(cancellationToken);

        return Ok();
    }

    /// <summary>
    /// Updates the text of an existing comment. Only the author of the comment is authorized to make edits.
    /// </summary>
    /// <param name="id">The comment's primary key ID.</param>
    /// <param name="request">Contains the revised comment body.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK, HTTP 403 Forbidden if not the author, or HTTP 404 Not Found.</returns>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> EditComment(int id, [FromBody] SetCommentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var body = request.Body.Trim();
        if (body.Length == 0)
        {
            return BadRequest("Comment can't be empty.");
        }

        if (body.Length > MaxBodyLength)
        {
            return BadRequest($"Comment can't be longer than {MaxBodyLength} characters.");
        }

        var comment = await _context.Comments.FindAsync([id], cancellationToken);
        if (comment is null)
        {
            return NotFound();
        }

        // Security check: ensure the caller is indeed the author of this comment
        if (comment.UserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        comment.Body = body;
        comment.EditedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok();
    }

    /// <summary>
    /// Deletes a comment. Only the original author is authorized to delete it.
    /// </summary>
    /// <param name="id">The comment ID to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP 200 OK, or HTTP 403 Forbidden if not the author.</returns>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteComment(int id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var comment = await _context.Comments.FindAsync([id], cancellationToken);
        if (comment is null)
        {
            return Ok();
        }

        // Security check: verify that only the author can delete their comment
        if (comment.UserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok();
    }
}
