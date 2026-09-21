using System.Diagnostics.CodeAnalysis;

namespace VideoGameLibrary.Shared;

public class VideoGameDto
{
    public VideoGameDto() { }

    [SetsRequiredMembers]
    public VideoGameDto(VideoGame game)
    {
        Id = game.Id;
        Title = game.Title;
        Summary = game.Summary;
        Publisher = game.Publisher;
        Developer = game.Developer;
        ReleaseDate = game.ReleaseDate;
        MetacriticScore = game.MetacriticScore;
        HowLongToBeat = game.HowLongToBeat;
        Genres = game.Genres.Select(g => g.Name).ToList();
        Platforms = game.Platforms.Select(p => p.Name).ToList();
    }

    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Summary { get; set; }
    public required string Publisher { get; set; }
    public required string Developer { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public int? MetacriticScore { get; set; }
    public int? HowLongToBeat { get; set; }
    public List<string> Genres { get; set; } = [];
    public List<string> Platforms { get; set; } = [];
}