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
            ["pageNumber"] = parameters.PageNumber.ToString(),
            ["pageSize"] = parameters.PageSize.ToString()
        };

        var uri = QueryHelpers.AddQueryString("/videogame", queryParams);

        return await _httpClient.GetFromJsonAsync<PagedResult<VideoGameDto>>(uri, cancellationToken);
    }
}