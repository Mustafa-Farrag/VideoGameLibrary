namespace VideoGameLibrary.Shared;

/// <summary>
/// Holds search, filter, sorting, and pagination criteria sent by the client when browsing games.
/// </summary>
/// <remarks>
/// This object bundles all possible URL query parameters into a single structured model.
/// ASP.NET Core automatically binds query parameters in the URL (like ?searchTerm=halo&amp;sortBy=score&amp;pageNumber=2)
/// into this object.
/// </remarks>
public class GameQueryParameters
{
    /// <summary>
    /// Free-text search phrase entered by the user to match against game titles.
    /// </summary>
    public string? SearchTerm { get; set; }

    /// <summary>
    /// Which attribute to sort the results by. Allowed options typically include "score", "date", or "name".
    /// </summary>
    public string? SortBy { get; set; }

    /// <summary>
    /// Whether to sort the list in descending order (highest/newest first) or ascending order (lowest/oldest first).
    /// Defaults to <c>true</c>.
    /// </summary>
    public bool SortDescending { get; set; } = true;

    /// <summary>
    /// Minimum threshold for the number of reviews a game must have before being shown in ranked lists.
    /// Prevents obscure titles with a single 100% review from dominating quality rankings. Defaults to 50.
    /// </summary>
    public int RatingCount { get; set; } = 50;

    /// <summary>
    /// An optional filter list of genre IDs. Only games belonging to these genres will be included.
    /// </summary>
    public List<long> GenreIds { get; set; } = [];

    /// <summary>
    /// An optional filter list of gaming platform IDs (e.g., PC, PS5). Only games available on these platforms will be included.
    /// </summary>
    public List<long> PlatformIds { get; set; } = [];

    /// <summary>
    /// If <c>true</c>, games that have not yet been released will be shown.
    /// If <c>false</c> (default), future and unreleased titles are excluded.
    /// </summary>
    public bool IncludeUnreleased { get; set; }

    /// <summary>
    /// The earliest release year to include (e.g., 2010). Games released before this year are filtered out.
    /// </summary>
    public int? FromYear { get; set; }

    /// <summary>
    /// The latest release year to include (e.g., 2024). Games released after this year are filtered out.
    /// </summary>
    public int? ToYear { get; set; }

    /// <summary>
    /// The 1-based page index of items being requested. Defaults to 1 (the first page).
    /// </summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// The maximum number of games to return in a single page. Defaults to 10.
    /// </summary>
    public int PageSize { get; set; } = 10;
}
