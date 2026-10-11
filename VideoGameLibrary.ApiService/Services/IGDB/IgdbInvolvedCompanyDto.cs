using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

/// <summary>
/// Represents a company's relationship with a video game (whether they developed it, published it, or both).
/// </summary>
public class IgdbInvolvedCompanyDto
{
    /// <summary>
    /// The company details (ID and name).
    /// </summary>
    [JsonPropertyName("company")]
    public IgdbLookupDto? Company { get; set; }

    /// <summary>
    /// Indicates whether this company was a developer (creator) of the game.
    /// </summary>
    [JsonPropertyName("developer")]
    public bool Developer { get; set; }

    /// <summary>
    /// Indicates whether this company was a publisher (distributor) of the game.
    /// </summary>
    [JsonPropertyName("publisher")]
    public bool Publisher { get; set; }
}
