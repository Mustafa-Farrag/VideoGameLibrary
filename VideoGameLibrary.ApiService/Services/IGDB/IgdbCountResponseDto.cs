using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

/// <summary>
/// Represents the JSON response structure from the IGDB count endpoint (/v4/games/count).
/// </summary>
public class IgdbCountResponseDto
{
    /// <summary>
    /// The total count of games matching the query filter in the IGDB database.
    /// </summary>
    [JsonPropertyName("count")]
    public int Count { get; set; }
}
