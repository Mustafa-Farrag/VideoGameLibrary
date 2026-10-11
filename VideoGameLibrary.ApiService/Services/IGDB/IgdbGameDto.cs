using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

/// <summary>
/// Raw response model directly mapped to video game objects returned from the external IGDB API.
/// </summary>
public class IgdbGameDto
{
    /// <summary>
    /// The unique game identifier on IGDB.
    /// </summary>
    [JsonPropertyName("id")]
    public long Id { get; set; }

    /// <summary>
    /// The game's name / title.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// A textual synopsis or summary of the game.
    /// </summary>
    [JsonPropertyName("summary")]
    public string? Summary { get; set; }

    /// <summary>
    /// The average rating score on IGDB (0 - 100), or null if not rated yet.
    /// </summary>
    [JsonPropertyName("rating")]
    public double? Rating { get; set; }

    /// <summary>
    /// Total count of reviews/ratings received on IGDB.
    /// </summary>
    [JsonPropertyName("rating_count")]
    public int? RatingCount { get; set; }

    /// <summary>
    /// The initial release date represented as a Unix epoch timestamp in seconds.
    /// </summary>
    [JsonPropertyName("first_release_date")]
    public long? FirstReleaseDate { get; set; }

    /// <summary>
    /// List of genres associated with this game in IGDB.
    /// </summary>
    [JsonPropertyName("genres")]
    public List<IgdbLookupDto>? Genres { get; set; }

    /// <summary>
    /// List of platforms on which this game was released.
    /// </summary>
    [JsonPropertyName("platforms")]
    public List<IgdbLookupDto>? Platforms { get; set; }

    /// <summary>
    /// List of companies involved in developing or publishing this game.
    /// </summary>
    [JsonPropertyName("involved_companies")]
    public List<IgdbInvolvedCompanyDto>? InvolvedCompanies { get; set; }

    /// <summary>
    /// Details regarding the game's official cover artwork.
    /// </summary>
    [JsonPropertyName("cover")]
    public IgdbCoverDto? Cover { get; set; }
}
