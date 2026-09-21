using System.Text.Json.Serialization;

namespace VideoGameLibrary.ApiService.Services.Igdb;

// Shape of the response from POST https://api.igdb.com/v4/games/count
public class IgdbCountResponseDto
{
    [JsonPropertyName("count")]
    public int Count { get; set; }
}
