namespace VideoGameLibrary.Shared;

/// <summary>
/// A Data Transfer Object (DTO) containing detailed information about a single video game.
/// </summary>
/// <remarks>
/// A DTO is a simple data container used to transfer information between different layers
/// (like the ApiService backend and the Web frontend) without exposing internal database entities or raw third-party payloads.
/// </remarks>
public class VideoGameDto
{
    /// <summary>
    /// The unique identifier of the game (originating from IGDB).
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// The official title or name of the video game.
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// The alphanumeric ID representing the cover image file in the IGDB CDN / image cache (or null if unavailable).
    /// </summary>
    public string? CoverImageId { get; set; }

    /// <summary>
    /// A textual synopsis or description explaining the storyline and premise of the game.
    /// </summary>
    public required string Summary { get; set; }

    /// <summary>
    /// The name of the publishing company responsible for distributing the game.
    /// </summary>
    public required string Publisher { get; set; }

    /// <summary>
    /// The name of the studio or game development company that made the game.
    /// </summary>
    public required string Developer { get; set; }

    /// <summary>
    /// The initial release date of the game (calendar date without specific time), if known.
    /// </summary>
    public DateOnly? ReleaseDate { get; set; }

    /// <summary>
    /// The aggregated community or critic score (typically on a 0 to 100 percentage scale), if available.
    /// </summary>
    public int? Rating { get; set; }

    /// <summary>
    /// A list of categories or genres this game falls into (e.g., Action, RPG, Sci-Fi).
    /// </summary>
    public List<LookupItemDto> Genres { get; set; } = [];

    /// <summary>
    /// A list of gaming hardware platforms on which this game is playable (e.g., PC, PlayStation 5, Xbox Series X, Nintendo Switch).
    /// </summary>
    public List<LookupItemDto> Platforms { get; set; } = [];
}
