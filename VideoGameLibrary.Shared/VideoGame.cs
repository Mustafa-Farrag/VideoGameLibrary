namespace VideoGameLibrary.Shared;

public class VideoGame
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string Summary { get; set; }

    public required string Publisher { get; set; }

    public required string Developer { get; set; }

    public DateOnly? ReleaseDate { get; set; }

    public byte? MetacriticScore { get; set; }

    public short? HowLongToBeat { get; set; }

    public ICollection<Genre> Genres { get; set; } = [];

    public ICollection<Platform> Platforms { get; set; } = [];
}