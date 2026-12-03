using System.Net.Http.Headers;
using System.Text;
using VideoGameLibrary.ApiService.Services.Igdb;
using VideoGameLibrary.Shared;

namespace VideoGameLibrary.ApiService.Services.IGDB;

/// <summary>
/// Service responsible for communicating with the external Internet Game Database (IGDB) REST API.
/// </summary>
/// <remarks>
/// This service handles:
/// <list type="bullet">
///   <item><description>OAuth2 authentication with Twitch using client credentials and caching the access token.</description></item>
///   <item><description>Constructing Apicalypse query syntax used by IGDB to filter, sort, and paginate games.</description></item>
///   <item><description>Downloading binary cover images from the IGDB image CDN.</description></item>
///   <item><description>Retrieving lookup lists for genres and gaming platforms.</description></item>
/// </list>
/// </remarks>
public class IgdbClientService
{
    /// <summary>
    /// Comma-separated list of IGDB field paths to include in game query responses.
    /// Requesting only necessary fields keeps network payloads compact and fast.
    /// </summary>
    private const string GameFields =
        "id, name, summary, rating, rating_count, first_release_date, cover.image_id, " +
        "genres.id, genres.name, platforms.id, platforms.name, " +
        "involved_companies.company.id, involved_companies.company.name, " +
        "involved_companies.developer, involved_companies.publisher";

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<IgdbClientService> _logger;

    // Cached OAuth token state shared across requests
    private static string? _accessToken;
    private static DateTime _tokenExpiry = DateTime.MinValue;
    private static readonly SemaphoreSlim _tokenLock = new(1, 1);

    /// <summary>
    /// Initializes a new instance of <see cref="IgdbClientService"/>.
    /// </summary>
    /// <param name="httpClient">The configured HTTP client for making web requests.</param>
    /// <param name="config">Configuration source to access IGDB ClientId and ClientSecret keys.</param>
    /// <param name="logger">Logger instance to record events like token refreshes.</param>
    public IgdbClientService(HttpClient httpClient, IConfiguration config, ILogger<IgdbClientService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Checks whether the cached Twitch OAuth access token exists and has not yet expired.
    /// </summary>
    private static bool TokenIsValid() =>
        !string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiry;

    /// <summary>
    /// Ensures that a valid Twitch OAuth access token is available before making any IGDB API calls.
    /// Refreshes the token via HTTP POST if it is missing or expired, using a semaphore lock for thread safety.
    /// </summary>
    /// <param name="ct">A cancellation token to cancel the operation.</param>
    private async Task EnsureAuthenticatedAsync(CancellationToken ct)
    {
        if (TokenIsValid())
            return;

        // Ensure only one thread at a time performs the token refresh
        await _tokenLock.WaitAsync(ct);
        try
        {
            // Double-check after acquiring the lock in case another thread just completed the refresh
            if (TokenIsValid())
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
            // Subtract 60 seconds buffer to refresh slightly before hard expiry
            _tokenExpiry = DateTime.UtcNow.AddSeconds(tokenData.ExpiresIn - 60);

            _logger.LogInformation("Successfully refreshed IGDB OAuth Access Token.");
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    /// <summary>
    /// Searches games in IGDB matching query criteria and simultaneously counts the total matching games.
    /// </summary>
    /// <param name="query">Filtering, sorting, search keyword, and pagination parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A tuple containing the page of game objects and the total count of matches.</returns>
    public async Task<(List<IgdbGameDto> Games, int TotalCount)> SearchGamesAsync(
        GameQueryParameters query, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);

        // Fetch games list and total count concurrently in parallel for better performance
        var gamesTask = PostGamesQueryAsync(BuildGamesQueryBody(query), ct);
        var countTask = PostGamesCountAsync(BuildGamesCountBody(query), ct);
        await Task.WhenAll(gamesTask, countTask);

        return (gamesTask.Result, countTask.Result);
    }

    /// <summary>
    /// Fetches full details for a single game from IGDB by its unique ID.
    /// </summary>
    /// <param name="id">The IGDB game identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The game details if found, or null.</returns>
    public async Task<IgdbGameDto?> GetGameByIdAsync(long id, CancellationToken ct = default)
    {
        await EnsureAuthenticatedAsync(ct);
        var body = $"fields {GameFields}; where id = {id};";
        var games = await PostGamesQueryAsync(body, ct);
        return games.FirstOrDefault();
    }

    /// <summary>
    /// Fetches full details for multiple games by their IDs in a single batch request.
    /// </summary>
    /// <param name="ids">Collection of IGDB game IDs.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of matching game records.</returns>
    public async Task<List<IgdbGameDto>> GetGamesByIdsAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0) return [];

        await EnsureAuthenticatedAsync(ct);
        var body = $"fields {GameFields}; where id = ({string.Join(",", ids)}); limit {ids.Count};";
        return await PostGamesQueryAsync(body, ct);
    }

    /// <summary>
    /// Translates our high-level <see cref="GameQueryParameters"/> into the Apicalypse text query language expected by IGDB.
    /// </summary>
    private static string BuildGamesQueryBody(GameQueryParameters query)
    {
        var sb = new StringBuilder();
        sb.Append($"fields {GameFields}; ");

        sb.Append(BuildWhereClause(query));

        // Sort always applies, searching or not. The search term is a plain 'where'
        // filter (see BuildWhereClause), never IGDB's 'search' keyword, because that
        // keyword rejects any explicit sort with a 406.
        var sortField = query.SortBy?.ToLowerInvariant() switch
        {
            "score" => "rating",
            "date" => "first_release_date",
            "name" => "name",
            _ => "first_release_date"
        };
        sb.Append($"sort {sortField} {(query.SortDescending ? "desc" : "asc")}; ");

        // Calculate pagination offset: (Page 1 -> offset 0, Page 2 -> offset 10, etc.)
        var offset = (query.PageNumber - 1) * query.PageSize;
        sb.Append($"limit {query.PageSize}; offset {offset};");

        return sb.ToString();
    }

    /// <summary>
    /// Builds the Apicalypse query body used for counting total matching results.
    /// </summary>
    private static string BuildGamesCountBody(GameQueryParameters query)
    {
        var sb = new StringBuilder();
        sb.Append($"fields {GameFields}; ");

        sb.Append(BuildWhereClause(query));

        return sb.ToString();
    }

    /// <summary>
    /// Constructs the Apicalypse 'where' filter expression based on minimum ratings, release dates, genres, and platforms.
    /// </summary>
    private static string BuildWhereClause(GameQueryParameters query)
    {
        var clauses = new List<string>
        {
            // Only include games with either at least X reviews or unrated games
            $"((rating_count >= {query.RatingCount} & rating != null) | (rating = null))"
        };

        // Name search: every word must appear somewhere in the title (any order,
        // case-insensitive), e.g. "zelda breath" matches "The Legend of Zelda:
        // Breath of the Wild". Applied as a filter rather than IGDB's 'search'
        // keyword so sorting keeps working while searching.
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            foreach (var word in SearchWords(query.SearchTerm))
            {
                clauses.Add($"name ~ *\"{EscapeApicalypse(word)}\"*");
            }
        }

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

    /// <summary>
    /// Escapes backslashes and double quotes in user input to prevent query syntax injection into IGDB Apicalypse statements.
    /// </summary>
    private static string EscapeApicalypse(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    /// <summary>
    /// Splits a search term into words (capped) so each can be matched independently, in any order.
    /// </summary>
    private static IEnumerable<string> SearchWords(string term) =>
        term.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(6);

    /// <summary>
    /// Sends an HTTP POST containing an Apicalypse query body to the IGDB games endpoint.
    /// </summary>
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

    /// <summary>
    /// Sends an HTTP POST containing an Apicalypse query body to the IGDB games/count endpoint.
    /// </summary>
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

    /// <summary>
    /// Fetches lookup items (such as genres or platforms) from IGDB in bulk.
    /// </summary>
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

    /// <summary>
    /// Retrieves all game genres from IGDB.
    /// </summary>
    public Task<List<IgdbLookupDto>> GetGenresAsync(CancellationToken ct = default)
        => FetchIgdbLookupsAsync("genres", ct);

    /// <summary>
    /// Retrieves all gaming platforms from IGDB.
    /// </summary>
    public Task<List<IgdbLookupDto>> GetPlatformsAsync(CancellationToken ct = default)
        => FetchIgdbLookupsAsync("platforms", ct);

    /// <summary>
    /// Downloads a game's cover image bytes directly from the IGDB image CDN.
    /// </summary>
    /// <param name="imageId">The IGDB image ID (e.g. "co2lbd").</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A tuple of byte array and HTTP content-type (e.g. "image/jpeg"), or null if unavailable.</returns>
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
