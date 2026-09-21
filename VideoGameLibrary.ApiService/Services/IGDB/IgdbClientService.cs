using System.Net.Http.Headers;
using VideoGameLibrary.ApiService.Services.Igdb;

namespace VideoGameLibrary.ApiService.Services.IGDB;

public class IgdbClientService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<IgdbClientService> _logger;
    private string? _accessToken;
    private DateTime _tokenExpiry = DateTime.MinValue;

    public IgdbClientService(HttpClient httpClient, IConfiguration config, ILogger<IgdbClientService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
    }

    private async Task EnsureAuthenticatedAsync(CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiry)
            return;

        var clientId = _config["IGDB:ClientId"];
        var clientSecret = _config["IGDB:ClientSecret"];

        var tokenParams = new Dictionary<string, string>
        {
            ["client_id"] = clientId!,
            ["client_secret"] = clientSecret!,
            ["grant_type"] = "client_credentials"
        };

        using var content = new FormUrlEncodedContent(tokenParams);
        var response = await _httpClient.PostAsync("https://id.twitch.tv/oauth2/token", content, ct);

        response.EnsureSuccessStatusCode();

        var tokenData = await response.Content.ReadFromJsonAsync<TwitchTokenResponse>(cancellationToken: ct);

        _accessToken = tokenData!.AccessToken;
        _tokenExpiry = DateTime.UtcNow.AddSeconds(tokenData.ExpiresIn - 60);

        _logger.LogInformation("Successfully refreshed IGDB OAuth Access Token.");
    }

    public async Task<List<IgdbGameDto>> GetTopRatedGamesAsync(int limit = 20, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);

        var clientId = _config["IGDB:ClientId"];
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games");
        request.Headers.Add("Client-ID", clientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        request.Content = new StringContent($"fields name, summary, rating, first_release_date, genres.name, platforms.name; where total_rating_count > 100; sort total_rating desc; limit {limit};");

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<IgdbGameDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<List<IgdbGameDto>> SearchGamesAsync(string title, int limit = 10, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);

        var clientId = _config["IGDB:ClientId"];
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games");
        request.Headers.Add("Client-ID", clientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        request.Content = new StringContent($"search \"{title}\"; fields name, summary, rating, first_release_date, genres.name, platforms.name; limit {limit};");

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<IgdbGameDto>>(cancellationToken: ct) ?? [];
    }

    private async Task<List<IgdbLookupDto>> FetchIgdbLookupsAsync(string endpoint, CancellationToken ct)
    {
        await EnsureAuthenticatedAsync(ct);

        var clientId = _config["IGDB:ClientId"];
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.igdb.com/v4/{endpoint}");

        request.Headers.Add("Client-ID", clientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        request.Content = new StringContent("fields name; limit 500; sort name asc;");

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var data = await response.Content.ReadFromJsonAsync<List<IgdbLookupDto>>(cancellationToken: ct);
        return data ?? [];
    }

    public Task<List<IgdbLookupDto>> GetGenresAsync(CancellationToken ct = default)
        => FetchIgdbLookupsAsync("genres", ct);

    public Task<List<IgdbLookupDto>> GetPlatformsAsync(CancellationToken ct = default)
        => FetchIgdbLookupsAsync("platforms", ct);
}
