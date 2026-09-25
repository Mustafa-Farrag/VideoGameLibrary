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
