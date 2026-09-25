namespace VideoGameLibrary.Shared;

// Built directly from live IGDB results now - there's no VideoGame DB entity
// backing this anymore, see VideoGameController.MapToDto in the ApiService project.
public class VideoGameDto
{
    public long Id { get; set; }
    public required string Title { get; set; }
    // IGDB's raw image_id, e.g. "co1wyy" - the Web project builds the actual
    // <img> src from this (see /covers/{imageId} in VideoGameLibrary.Web).
    public string? CoverImageId { get; set; }
    public required string Summary { get; set; }
    public required string Publisher { get; set; }
    public required string Developer { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public int? Rating { get; set; }
    public List<LookupItemDto> Genres { get; set; } = [];
    public List<LookupItemDto> Platforms { get; set; } = [];
}
