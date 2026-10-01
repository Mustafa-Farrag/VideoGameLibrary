using Microsoft.AspNetCore.WebUtilities;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.Web.Services;

public class VideoGameApiClient
{
    private readonly HttpClient _httpClient;

    public VideoGameApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PagedResult<VideoGameDto>?> GetVideoGamesAsync(GameQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        // List<KeyValuePair<,>> (not a Dictionary) so genreIds/platformIds can
        // appear multiple times - QueryHelpers.AddQueryString supports repeated
        // keys this way, and ASP.NET Core model-binds repeated keys into a List<long>.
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

    public async Task<List<LookupItemDto>> GetGenresAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<LookupItemDto>>("/lookup/genres", cancellationToken) ?? [];
    }

    public async Task<List<LookupItemDto>> GetPlatformsAsync(CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetFromJsonAsync<List<LookupItemDto>>("/lookup/platforms", cancellationToken) ?? [];
    }

    public async Task<List<VideoGameDto>> GetVideoGamesBatchAsync(List<long> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0) return [];

        var queryParams = ids.Select(id => new KeyValuePair<string, string?>("ids", id.ToString()));
        var uri = QueryHelpers.AddQueryString("/videogame/batch", queryParams);

        return await _httpClient.GetFromJsonAsync<List<VideoGameDto>>(uri, cancellationToken) ?? [];
    }

    public async Task<List<long>> GetFavoriteIdsAsync(string userId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/favorite");
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return [];

        return await response.Content.ReadFromJsonAsync<List<long>>(cancellationToken) ?? [];
    }

    public async Task<bool> IsFavoriteAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/favorite/{gameId}");
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return false;

        return await response.Content.ReadFromJsonAsync<bool>(cancellationToken);
    }

    public async Task AddFavoriteAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/favorite/{gameId}");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task RemoveFavoriteAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/favorite/{gameId}");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task PurgeAccountDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/account-data");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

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

    public async Task SetRatingAsync(string userId, long gameId, int score, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/rating/{gameId}")
        {
            Content = JsonContent.Create(new SetRatingRequest(score))
        };
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task ClearRatingAsync(string userId, long gameId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/rating/{gameId}");
        request.Headers.Add("X-User-Id", userId);
        await _httpClient.SendAsync(request, cancellationToken);
    }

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

    public async Task<bool> DeleteCommentAsync(string userId, int commentId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/comment/{commentId}");
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    // Used by the /covers/{imageId} proxy endpoint in this project's Program.cs -
    // apiservice isn't externally exposed, so the browser can't hit it directly.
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
