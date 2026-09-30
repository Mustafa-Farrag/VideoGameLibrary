namespace VideoGameLibrary.ApiService.Models;

// UserId is Web's Identity user id and IgdbGameId is IGDB's game id - same as
// Favorite and Rating, no FKs since neither lives in this DbContext. No username
// is stored: Web looks names up through Identity at render time.
public class Comment
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public long IgdbGameId { get; set; }
    public required string Body { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EditedAt { get; set; }
}
