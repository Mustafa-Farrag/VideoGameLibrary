using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

public class IgdbGameDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("summary")]
    public string? Summary { get; set; }

    [JsonPropertyName("rating")]
    public double? Rating { get; set; }

    [JsonPropertyName("rating_count")]
    public int? RatingCount { get; set; }

    [JsonPropertyName("first_release_date")]
    public long? FirstReleaseDate { get; set; }

    [JsonPropertyName("genres")]
    public List<IgdbLookupDto>? Genres { get; set; }

    [JsonPropertyName("platforms")]
    public List<IgdbLookupDto>? Platforms { get; set; }

    [JsonPropertyName("involved_companies")]
    public List<IgdbInvolvedCompanyDto>? InvolvedCompanies { get; set; }

    [JsonPropertyName("cover")]
    public IgdbCoverDto? Cover { get; set; }
}
