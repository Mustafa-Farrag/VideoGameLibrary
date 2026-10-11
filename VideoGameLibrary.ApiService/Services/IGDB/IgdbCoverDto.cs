using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

/// <summary>
/// Represents cover art image information returned by the IGDB API.
/// </summary>
public class IgdbCoverDto
{
    /// <summary>
    /// The unique image identifier (e.g., "co2lbd") used to construct image URLs on the IGDB CDN.
    /// </summary>
    [JsonPropertyName("image_id")]
    public string ImageId { get; set; } = string.Empty;
}
