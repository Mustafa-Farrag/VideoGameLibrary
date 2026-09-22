using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

public class IgdbCoverDto
{
    [JsonPropertyName("image_id")]
    public string ImageId { get; set; } = string.Empty;
}
