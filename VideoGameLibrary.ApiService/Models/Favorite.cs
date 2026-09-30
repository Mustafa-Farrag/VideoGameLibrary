namespace VideoGameLibrary.ApiService.Models;

// UserId is the Identity user's Id (a string GUID) from Web's ApplicationUser -
// there's no FK to an actual Users table here since Identity lives in a
// different DbContext/project. IgdbGameId is IGDB's own game id, same as
// everywhere else in this app - there's no local Games table to reference either.
public class Favorite
{
    public required string UserId { get; set; }
    public long IgdbGameId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
