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
        var queryParams = new Dictionary<string, string?>
        {
            ["searchTerm"] = parameters.SearchTerm,
            ["sortBy"] = parameters.SortBy,
            ["sortDescending"] = parameters.SortDescending.ToString().ToLowerInvariant(),
            ["ratingCount"] = parameters.RatingCount.ToString(),
            ["pageNumber"] = parameters.PageNumber.ToString(),
            ["pageSize"] = parameters.PageSize.ToString()
        };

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
