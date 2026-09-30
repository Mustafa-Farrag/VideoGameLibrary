namespace VideoGameLibrary.Shared;

// MyScore is null for anonymous callers and for users who haven't rated the game.
// Distribution is always the same 5 buckets, highest first, for the left-panel bars.
public record RatingSummaryDto(double? Average, int Count, int? MyScore, List<RatingBucketDto> Distribution);

public record RatingBucketDto(string Label, int Count);

public record SetRatingRequest(int Score);
