using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

// Maps IGDB's involved_companies: a company tagged per-game as developer and/or publisher
// (both flags can be true for the same company on the same game).
public class IgdbInvolvedCompanyDto
{
    [JsonPropertyName("company")]
    public IgdbLookupDto? Company { get; set; }

    [JsonPropertyName("developer")]
    public bool Developer { get; set; }

    [JsonPropertyName("publisher")]
    public bool Publisher { get; set; }
}
