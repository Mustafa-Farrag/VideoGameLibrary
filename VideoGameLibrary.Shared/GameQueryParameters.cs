namespace VideoGameLibrary.Shared;

public class GameQueryParameters
{
    public string? SearchTerm { get; set; }
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; } = true;
    public int RatingCount { get; set; } = 50;
    public List<long> GenreIds { get; set; } = [];
    public List<long> PlatformIds { get; set; } = [];
    public bool IncludeUnreleased { get; set; }
    public int? FromYear { get; set; }
    public int? ToYear { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
