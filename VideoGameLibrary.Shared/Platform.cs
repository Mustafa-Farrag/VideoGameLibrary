using System.ComponentModel.DataAnnotations;

namespace VideoGameLibrary.Shared;

public class Platform
{
    [Key]
    public required string Name { get; set; }

    public ICollection<VideoGame> VideoGames { get; set; } = [];
}