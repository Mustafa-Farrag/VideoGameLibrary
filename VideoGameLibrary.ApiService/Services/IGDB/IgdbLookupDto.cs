using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

/// <summary>
/// Lightweight model representing a generic entity with an ID and name from IGDB (e.g., a genre, company, or platform).
/// </summary>
public class IgdbLookupDto
{
    /// <summary>
    /// The unique identifier assigned by IGDB.
    /// </summary>
    [JsonPropertyName("id")]
    public long Id { get; set; }

    /// <summary>
    /// The display name of the entity.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}