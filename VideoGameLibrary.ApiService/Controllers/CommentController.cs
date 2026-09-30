using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Models;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Controllers;

// Same trust model as FavoriteController/RatingController: ApiService is
// internal-only, so it trusts the X-User-Id header Web attaches after validating
// the Identity cookie. Not output-cached - responses include per-caller IsMine.
[ApiController]
[Route("comment")]
public class CommentController : ControllerBase
{
    private const int MaxBodyLength = 1000;
    private const int MaxPageSize = 50;

    private readonly VideoGamesLibraryContext _context;

    public CommentController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    private bool TryGetUserId(out string userId)
    {
        userId = Request.Headers["X-User-Id"].ToString();
        return !string.IsNullOrWhiteSpace(userId);
    }

    [HttpGet("game/{gameId:long}")]
    public async Task<ActionResult<PagedResult<CommentDto>>> GetComments(
        long gameId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        // Empty string for anonymous callers, which never equals a real UserId.
        TryGetUserId(out var callerId);

        var gameComments = _context.Comments.Where(c => c.IgdbGameId == gameId);
        var totalCount = await gameComments.CountAsync(cancellationToken);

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
                _context.Ratings
                    .Where(r => r.IgdbGameId == c.IgdbGameId && r.UserId == c.UserId)
                    .Select(r => (int?)r.Score)
                    .FirstOrDefault(),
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

        // Plain 403: Forbid() needs an authentication scheme, which ApiService doesn't have.
        if (comment.UserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        comment.Body = body;
        comment.EditedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok();
    }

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

        if (comment.UserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok();
    }
}
