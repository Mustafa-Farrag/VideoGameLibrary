using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.ApiService.Data;

namespace VideoGameLibrary.ApiService.Controllers;

// Same trust model as Favorite/Rating/Comment controllers: internal-only,
// trusts X-User-Id. Always purges the CALLER's own data - no route parameter
// for an arbitrary user id, so this can never be pointed at someone else's account.
[ApiController]
[Route("account-data")]
public class AccountDataController : ControllerBase
{
    private readonly VideoGamesLibraryContext _context;

    public AccountDataController(VideoGamesLibraryContext context)
    {
        _context = context;
    }

    [HttpDelete]
    public async Task<IActionResult> PurgeMyData(CancellationToken cancellationToken)
    {
        var userId = Request.Headers["X-User-Id"].ToString();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await _context.Favorites.Where(f => f.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await _context.Ratings.Where(r => r.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await _context.Comments.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);

        return Ok();
    }
}
