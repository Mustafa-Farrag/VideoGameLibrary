namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity recording that a user marked a specific video game as one of their favorites.
/// </summary>
/// <remarks>
/// This entity uses a composite primary key consisting of both <see cref="UserId"/> and <see cref="IgdbGameId"/>.
/// A user can only favorite a specific game once.
/// </remarks>
public class Favorite
{
    /// <summary>
    /// Foreign identifier of the user who favorited the game (links to AspNetUsers table).
    /// Part of the composite primary key.
    /// </summary>
    public required string UserId { get; set; }

    /// <summary>
    /// Identifier of the video game from IGDB that was favorited.
    /// Part of the composite primary key.
    /// </summary>
    public long IgdbGameId { get; set; }

    /// <summary>
    /// The exact UTC timestamp when the user added this game to their favorites list.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
