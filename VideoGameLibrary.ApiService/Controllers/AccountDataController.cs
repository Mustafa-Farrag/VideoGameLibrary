using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;

namespace VideoGameLibrary.ApiService.Controllers;

/// <summary>
/// API controller handling account lifecycle events, such as deleting user-generated data.
/// </summary>
/// <remarks>
/// In ASP.NET Core, an <see cref="ApiControllerAttribute"/> marks a class as an HTTP Web API controller.
/// Routes map incoming URL paths (here, <c>/account-data</c>) to actions inside this controller.
/// </remarks>
[ApiController]
[Route("account-data")]
public class AccountDataController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;

    /// <summary>
    /// Initializes a new instance of <see cref="AccountDataController"/>.
    /// </summary>
    /// <param name="context">The database context injected via ASP.NET Core dependency injection.</param>
    public AccountDataController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Permanently deletes all personal data (favorites, ratings, and comments) associated with the requesting user.
    /// </summary>
    /// <remarks>
    /// This endpoint is triggered when a user deletes their account from the web application,
    /// fulfilling privacy and data retention compliance (GDPR/Right to Be Forgotten).
    /// </remarks>
    /// <param name="cancellationToken">A token to abort database operations if the HTTP request is canceled.</param>
    /// <returns>HTTP 200 OK on success, or HTTP 401 Unauthorized if the user identification header is missing.</returns>
    [HttpDelete]
    public async Task<IActionResult> PurgeMyData(CancellationToken cancellationToken)
    {
        // Read the authenticated user ID supplied in the X-User-Id header by the frontend
        var userId = Request.Headers["X-User-Id"].ToString();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        // Execute bulk delete queries directly in the database without loading entities into memory first
        await _context.Favorites.Where(f => f.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await _context.Ratings.Where(r => r.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await _context.Comments.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);

        return Ok();
    }
}
