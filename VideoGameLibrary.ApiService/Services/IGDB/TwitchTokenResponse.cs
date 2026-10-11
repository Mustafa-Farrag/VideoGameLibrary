using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.IGDB;

/// <summary>
/// Represents the JSON response returned by Twitch OAuth2 when authenticating with Client Credentials.
/// </summary>
/// <remarks>
/// IGDB is owned by Twitch/Amazon. Accessing the IGDB API requires exchanging a Client ID
/// and Client Secret for an OAuth bearer access token at https://id.twitch.tv/oauth2/token.
/// </remarks>
public class TwitchTokenResponse
{
    /// <summary>
    /// The bearer access token used in HTTP Authorization headers for subsequent IGDB queries.
    /// </summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// The number of seconds until this access token expires (typically around 60 days).
    /// </summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    /// <summary>
    /// The type of token issued, typically "bearer".
    /// </summary>
    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = string.Empty;
}
