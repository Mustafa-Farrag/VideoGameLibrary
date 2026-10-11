namespace VideoGameLibrary.Shared;

/// <summary>
/// Aggregated summary of community ratings for a video game, along with the current user's rating.
/// </summary>
/// <remarks>
/// This object is returned to the frontend to render the rating score, star widget,
/// rating counts, and breakdown bars showing how scores are distributed across buckets.
/// </remarks>
/// <param name="Average">The mathematical mean of all user ratings (1-100), or null if no ratings exist yet.</param>
/// <param name="Count">The total number of users who rated this game.</param>
/// <param name="MyScore">The score (1-100) assigned by the currently authenticated user, or null if unrated.</param>
/// <param name="Distribution">A list of score distribution buckets (e.g., 81-100, 61-80) showing score frequencies.</param>
public record RatingSummaryDto(
    double? Average,
    int Count,
    int? MyScore,
    List<RatingBucketDto> Distribution);

/// <summary>
/// Represents a single range bracket in a rating distribution chart (histogram).
/// </summary>
/// <param name="Label">The user-friendly text label of the bracket (e.g., "81-100", "61-80").</param>
/// <param name="Count">The count of user ratings falling into this specific score range.</param>
public record RatingBucketDto(string Label, int Count);

/// <summary>
/// The HTTP request payload sent when a user submits or updates their rating for a game.
/// </summary>
/// <param name="Score">The rating score awarded by the user, expected between 1 (worst) and 100 (best).</param>
public record SetRatingRequest(int Score);
