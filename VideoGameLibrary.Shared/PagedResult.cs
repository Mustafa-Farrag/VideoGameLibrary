namespace VideoGameLibrary.Shared;

/// <summary>
/// A reusable container that wraps a paginated list of items together with pagination metadata.
/// </summary>
/// <remarks>
/// When requesting a large list of items (such as games or comments), fetching everything at once
/// can slow down the system and crash browsers. Instead, results are served in small "pages" (chunks).
/// This generic class carries the current slice of data along with information needed to build pagination buttons.
/// </remarks>
/// <typeparam name="T">The kind of object inside this page (e.g., VideoGameDto or CommentDto).</typeparam>
public class PagedResult<T>
{
    /// <summary>
    /// The actual items returned for the currently requested page.
    /// </summary>
    public List<T> Items { get; set; } = [];

    /// <summary>
    /// The total number of items available across all pages matching the query.
    /// Used by user interfaces to calculate how many total pages exist.
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// The current 1-based page number being viewed (e.g., page 1, page 2).
    /// </summary>
    public int PageNumber { get; set; }

    /// <summary>
    /// The maximum number of items requested per page (e.g., 10, 20).
    /// </summary>
    public int PageSize { get; set; }
}
