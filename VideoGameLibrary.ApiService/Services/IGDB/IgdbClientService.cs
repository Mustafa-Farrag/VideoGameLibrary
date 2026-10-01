using System.Net.Http.Headers;
using System.Text;
using VideoGameLibrary.ApiService.Services.Igdb;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Services.IGDB;

public class IgdbClientService
{
    private const string GameFields =
        "id, name, summary, rating, rating_count, first_release_date, cover.image_id, " +
        "genres.id, genres.name, platforms.id, platforms.name, " +
        "involved_companies.company.id, involved_companies.company.name, " +
        "involved_companies.developer, involved_companies.publisher";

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

    public async Task<(List<IgdbGameDto> Games, int TotalCount)> SearchGamesAsync(
        GameQueryParameters query, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);

        var games = await PostGamesQueryAsync(BuildGamesQueryBody(query), ct);
        var totalCount = await PostGamesCountAsync(BuildGamesCountBody(query), ct);

        return (games, totalCount);
    }

    public async Task<IgdbGameDto?> GetGameByIdAsync(long id, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);
        var body = $"fields {GameFields}; where id = {id};";
        var games = await PostGamesQueryAsync(body, ct);
        return games.FirstOrDefault();
    }

    // Used by the Favorites page - it only has a list of IGDB ids from our own
    // DB, this resolves them to full game details in one round trip.
    public async Task<List<IgdbGameDto>> GetGamesByIdsAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0) return [];

        await EnsureAuthenticatedAsync(ct);
        var body = $"fields {GameFields}; where id = ({string.Join(",", ids)}); limit {ids.Count};";
        return await PostGamesQueryAsync(body, ct);
    }

    private static string BuildGamesQueryBody(GameQueryParameters query)
    {
        var sb = new StringBuilder();
        sb.Append($"fields {GameFields}; ");

        var isSearching = !string.IsNullOrWhiteSpace(query.SearchTerm);

        if (isSearching)
        {
            sb.Append($"search \"{EscapeApicalypse(query.SearchTerm!)}\"; ");
        }

        sb.Append(BuildWhereClause(query));

        // IGDB rejects `sort` together with `search` (406) - search results are
        // always ordered by relevancy, so sort is simply skipped while searching.
        if (!isSearching)
        {
            var sortField = query.SortBy?.ToLowerInvariant() switch
            {
                "score" => "rating",
                "date" => "first_release_date",
                "name" => "name",
                _ => "first_release_date"
            };
            sb.Append($"sort {sortField} {(query.SortDescending ? "desc" : "asc")}; ");
        }

        var offset = (query.PageNumber - 1) * query.PageSize;
        sb.Append($"limit {query.PageSize}; offset {offset};");

        return sb.ToString();
    }

    private static string BuildGamesCountBody(GameQueryParameters query)
    {
        var sb = new StringBuilder();
        sb.Append($"fields {GameFields}; ");

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            sb.Append($"search \"{EscapeApicalypse(query.SearchTerm)}\"; ");
        }

        sb.Append(BuildWhereClause(query));

        return sb.ToString();
    }

    // Central place for every `where` condition - the rating/rating_count quality
    // filter, the released-games-only default, the optional year range, and
    // whatever genre/platform filter the caller supplied.
    // The rating clause is wrapped in its own parens so additional `&` conditions
    // AND onto the whole OR-group rather than just its last operand.
    private static string BuildWhereClause(GameQueryParameters query)
    {
        var clauses = new List<string>
        {
            $"((rating_count >= {query.RatingCount} & rating != null) | (rating = null))"
        };

        if (!query.IncludeUnreleased)
        {
            var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            clauses.Add($"first_release_date != null & first_release_date <= {nowUnix}");
        }

        if (query.FromYear is { } fromYear)
        {
            var fromUnix = new DateTimeOffset(fromYear, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
            clauses.Add($"first_release_date >= {fromUnix}");
        }

        if (query.ToYear is { } toYear)
        {
            var toUnix = new DateTimeOffset(toYear, 12, 31, 23, 59, 59, TimeSpan.Zero).ToUnixTimeSeconds();
            clauses.Add($"first_release_date <= {toUnix}");
        }

        if (query.GenreIds.Count > 0)
        {
            clauses.Add($"genres = ({string.Join(",", query.GenreIds)})");
        }

        if (query.PlatformIds.Count > 0)
        {
            clauses.Add($"platforms = ({string.Join(",", query.PlatformIds)})");
        }

        return $"where {string.Join(" & ", clauses)}; ";
    }

    private static string EscapeApicalypse(string value) => value.Replace("\"", "\\\"");

    private async Task<List<IgdbGameDto>> PostGamesQueryAsync(string body, CancellationToken ct)
    {
        var clientId = _config["IGDB:ClientId"];
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games");
        request.Headers.Add("Client-ID", clientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(body);

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<IgdbGameDto>>(cancellationToken: ct) ?? [];
    }

    private async Task<int> PostGamesCountAsync(string body, CancellationToken ct)
    {
        var clientId = _config["IGDB:ClientId"];
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games/count");
        request.Headers.Add("Client-ID", clientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(body);

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<IgdbCountResponseDto>(cancellationToken: ct);
        return result?.Count ?? 0;
    }

    private async Task<List<IgdbLookupDto>> FetchIgdbLookupsAsync(string endpoint, CancellationToken ct)
    {
        await EnsureAuthenticatedAsync(ct);

        var clientId = _config["IGDB:ClientId"];
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.igdb.com/v4/{endpoint}");

        request.Headers.Add("Client-ID", clientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        request.Content = new StringContent("fields id, name; limit 500; sort name asc;");

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var data = await response.Content.ReadFromJsonAsync<List<IgdbLookupDto>>(cancellationToken: ct);
        return data ?? [];
    }

    public Task<List<IgdbLookupDto>> GetGenresAsync(CancellationToken ct = default)
        => FetchIgdbLookupsAsync("genres", ct);

    public Task<List<IgdbLookupDto>> GetPlatformsAsync(CancellationToken ct = default)
        => FetchIgdbLookupsAsync("platforms", ct);

    public async Task<(byte[] Bytes, string ContentType)?> GetCoverImageAsync(string imageId, CancellationToken ct = default)
    {
        var cdnUrl = $"https://images.igdb.com/igdb/image/upload/t_cover_big/{imageId}.jpg";
        var response = await _httpClient.GetAsync(cdnUrl, ct);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
        return (bytes, contentType);
    }
}
