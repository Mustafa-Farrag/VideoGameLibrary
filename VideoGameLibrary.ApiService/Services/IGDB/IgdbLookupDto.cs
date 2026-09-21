using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

public class IgdbLookupDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}