namespace VideoGameLibrary.ApiService.Models;

// One rating per user per game (composite key set in VideoGamesLibraryContext).
// Score uses the same 1-100 scale as IGDB's own rating so the two compare directly.
// Like Favorite, UserId is Web's Identity user id and IgdbGameId is IGDB's game id -
// no FKs, since neither the users nor the games live in this DbContext.
public class Rating
{
    public required string UserId { get; set; }
    public long IgdbGameId { get; set; }
    public int Score { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
