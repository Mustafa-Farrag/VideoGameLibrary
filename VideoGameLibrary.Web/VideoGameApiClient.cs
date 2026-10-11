using Microsoft.AspNetCore.WebUtilities;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.Web.Services;

/// <summary>
/// Strongly-typed HTTP API client used by Blazor UI pages to communicate with the backend <c>ApiService</c>.
/// </summary>
/// <remarks>
/// This class encapsulates all HTTP communication details (URL construction, headers, JSON serialization/deserialization,
/// and error handling) so that Blazor components can interact with the backend using simple C# method calls.
/// In .NET Aspire, requests target the virtual service discovery hostname <c>https+http://apiservice</c>.
/// </remarks>
public class VideoGameApiClient
{
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of <see cref="VideoGameApiClient"/>.
    /// </summary>
    /// <param name="httpClient">The configured <see cref="HttpClient"/> instance injected by ASP.NET Core.</param>
    public VideoGameApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Searches and retrieves a paginated list of video games matching search terms, filters, and sorting criteria.
    /// </summary>
    /// <param name="parameters">The query parameters bundle (search term, genres, platforms, page number, etc.).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A <see cref="PagedResult{VideoGameDto}"/> containing the matched games, or null on error.</returns>
    public async Task<PagedResult<VideoGameDto>?> GetVideoGamesAsync(GameQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var queryParams = new List<KeyValuePair<string, string?>>
        {
            new("searchTerm", parameters.SearchTerm),
            new("sortBy", parameters.SortBy),
            new("sortDescending", parameters.SortDescending.ToString().ToLowerInvariant()),
            new("ratingCount", parameters.RatingCount.ToString()),
            new("includeUnreleased", parameters.IncludeUnreleased.ToString().ToLowerInvariant()),
            new("fromYear", parameters.FromYear?.ToString()),
            new("toYear", parameters.ToYear?.ToString()),
            new("pageNumber", parameters.PageNumber.ToString()),
            new("pageSize", parameters.PageSize.ToString())
        };

        foreach (var genreId in parameters.GenreIds)
        {
            queryParams.Add(new("genreIds", genreId.ToString()));
        }

        foreach (var platformId in parameters.PlatformIds)
        {
            queryParams.Add(new("platformIds", platformId.ToString()));
        }

        var uri = QueryHelpers.AddQueryString("/videogame", queryParams);

        return await _httpClient.GetFromJsonAsync<PagedResult<VideoGameDto>>(uri, cancellationToken);
    }

    /// <summary>
    /// Fetches the details of a single video game by its ID.
    /// </summary>
    /// <param name="id">The IGDB ID of the game.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The game DTO, or null if not found.</returns>
    public async Task<VideoGameDto?> GetVideoGameByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<VideoGameDto>($"/videogame/{id}", cancellationToken);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <summary>
    /// Fetches all available game genres for filter dropdowns.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of genre lookup items.</returns>
    public async Task<List<LookupItemDto>> GetGenresAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<LookupItemDto>>("/lookup/genres", cancellationToken) ?? [];
    }

    /// <summary>
    /// Fetches all available gaming platforms for filter dropdowns.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of platform lookup items.</returns>
    public async Task<List<LookupItemDto>> GetPlatformsAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<LookupItemDto>>("/lookup/platforms", cancellationToken) ?? [];
    }

    /// <summary>
    /// Fetches full game details for multiple game IDs in a single batched HTTP request.
    /// Used when rendering a user's bookmarked favorites grid.
    /// </summary>
    /// <param name="ids">List of game IDs to fetch.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of video game DTOs.</returns>
    public async Task<List<VideoGameDto>> GetVideoGamesBatchAsync(List<long> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0) return [];

        var queryParams = ids.Select(id => new KeyValuePair<string, string?>("ids", id.ToString()));
        var uri = QueryHelpers.AddQueryString("/videogame/batch", queryParams);

        return await _httpClient.GetFromJsonAsync<List<VideoGameDto>>(uri, cancellationToken) ?? [];
    }

    /// <summary>
    /// Retrieves the list of game IDs favorited by the specified user.
    /// </summary>
    /// <param name="userId">The ID of the user whose favorites are being queried.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of game IDs.</returns>
    public async Task<List<long>> GetFavoriteIdsAsync(string userId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/favorite");
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return [];

        return await response.Content.ReadFromJsonAsync<List<long>>(cancellationToken) ?? [];
    }

    /// <summary>
    /// Checks whether a specific game is in the specified user's favorites list.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if favorited; otherwise <c>false</c>.</returns>
    public async Task<bool> IsFavoriteAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/favorite/{gameId}");
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return false;

        return await response.Content.ReadFromJsonAsync<bool>(cancellationToken);
    }

    /// <summary>
    /// Adds a game to the specified user's favorites.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task AddFavoriteAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/favorite/{gameId}");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Removes a game from the specified user's favorites.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task RemoveFavoriteAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/favorite/{gameId}");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Requests the API service to purge all user-generated data (favorites, ratings, comments) for the given user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task PurgeAccountDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/account-data");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gets the community rating metrics and personal score for a game.
    /// </summary>
    /// <param name="userId">The optional logged-in user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A rating summary DTO with score breakdown and user rating.</returns>
    public async Task<RatingSummaryDto> GetRatingSummaryAsync(string? userId, long gameId, CancellationToken cancellationToken = default)
    {
        var empty = new RatingSummaryDto(null, 0, null, []);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/rating/{gameId}");
        if (userId is not null)
        {
            request.Headers.Add("X-User-Id", userId);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return empty;

        return await response.Content.ReadFromJsonAsync<RatingSummaryDto>(cancellationToken) ?? empty;
    }

    /// <summary>
    /// Submits or updates a user's rating score for a game.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="score">The rating score (1-100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task SetRatingAsync(string userId, long gameId, int score, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/rating/{gameId}")
        {
            Content = JsonContent.Create(new SetRatingRequest(score))
        };
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Removes a user's rating for a game.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task ClearRatingAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/rating/{gameId}");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Retrieves a paginated list of user comments for a game.
    /// </summary>
    /// <param name="userId">The current user ID (used by the API to populate the <c>IsMine</c> flag).</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="page">The page number.</param>
    /// <param name="pageSize">The number of comments per page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paged result containing comment DTOs.</returns>
    public async Task<PagedResult<CommentDto>> GetCommentsAsync(string? userId, long gameId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var empty = new PagedResult<CommentDto> { Items = [], TotalCount = 0, PageNumber = page, PageSize = pageSize };

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/comment/game/{gameId}?page={page}&pageSize={pageSize}");
        if (userId is not null)
        {
            request.Headers.Add("X-User-Id", userId);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return empty;

        return await response.Content.ReadFromJsonAsync<PagedResult<CommentDto>>(cancellationToken) ?? empty;
    }

    /// <summary>
    /// Submits a new comment for a game.
    /// </summary>
    /// <param name="userId">The author user ID.</param>
    /// <param name="gameId">The game ID.</param>
    /// <param name="body">The text content of the comment.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if created successfully; otherwise <c>false</c>.</returns>
    public async Task<bool> AddCommentAsync(string userId, long gameId, string body, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/comment/game/{gameId}")
        {
            Content = JsonContent.Create(new SetCommentRequest(body))
        };
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Edits an existing comment.
    /// </summary>
    /// <param name="userId">The user ID of the author.</param>
    /// <param name="commentId">The comment's ID.</param>
    /// <param name="body">The new text content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if successfully updated; otherwise <c>false</c>.</returns>
    public async Task<bool> EditCommentAsync(string userId, int commentId, string body, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/comment/{commentId}")
        {
            Content = JsonContent.Create(new SetCommentRequest(body))
        };
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Deletes a comment.
    /// </summary>
    /// <param name="userId">The user ID of the author.</param>
    /// <param name="commentId">The comment's ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> if successfully deleted; otherwise <c>false</c>.</returns>
    public async Task<bool> DeleteCommentAsync(string userId, int commentId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/comment/{commentId}");
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Downloads cover image bytes and Content-Type header from the API service for a given image ID.
    /// </summary>
    /// <param name="imageId">The IGDB image ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Tuple containing raw bytes and MIME content-type, or null if not found.</returns>
    public async Task<(byte[] Data, string ContentType)?> GetCoverAsync(string imageId, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync($"/videogame/cover/{imageId}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
        return (bytes, contentType);
    }
}
