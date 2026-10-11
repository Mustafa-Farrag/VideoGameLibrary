namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity recording a numerical score awarded to a game by a user.
/// </summary>
/// <remarks>
/// This entity uses a composite primary key consisting of (<see cref="UserId"/>, <see cref="IgdbGameId"/>).
/// Each user can have only one rating per game, which they can update or delete over time.
/// </remarks>
public class Rating
{
    /// <summary>
    /// Foreign identifier of the user submitting the rating. Part of the composite primary key.
    /// </summary>
    public required string UserId { get; set; }

    /// <summary>
    /// Identifier of the video game from IGDB being rated. Part of the composite primary key.
    /// </summary>
    public long IgdbGameId { get; set; }

    /// <summary>
    /// The rating score awarded by the user, ranging between 1 and 100.
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// The UTC timestamp when the user first rated this game.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The UTC timestamp when the user last modified their score for this game.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
