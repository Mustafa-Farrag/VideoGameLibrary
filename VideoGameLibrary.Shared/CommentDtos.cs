namespace VideoGameLibrary.Shared;

/// <summary>
/// Represents a user comment posted on a game details page.
/// </summary>
/// <remarks>
/// A C# <c>record</c> is an immutable reference type designed primarily to hold data.
/// This record delivers the comment's content, creation timestamp, author identity,
/// and whether the viewer is the author of this comment.
/// </remarks>
/// <param name="Id">The database primary key identifier for this specific comment.</param>
/// <param name="UserId">The unique identifier of the user account who wrote the comment.</param>
/// <param name="Body">The written text content of the comment.</param>
/// <param name="CreatedAt">The UTC date and time when the comment was initially created.</param>
/// <param name="EditedAt">The UTC date and time when the comment was last modified, or null if never edited.</param>
/// <param name="AuthorScore">The 1-100 score the author previously gave to this game, displayed alongside their review if available.</param>
/// <param name="IsMine">Indicates whether the current logged-in user is the author (enabling edit/delete controls in the UI).</param>
public record CommentDto(
    int Id,
    string UserId,
    string Body,
    DateTime CreatedAt,
    DateTime? EditedAt,
    int? AuthorScore,
    bool IsMine);

/// <summary>
/// The HTTP request payload sent when creating a new comment or updating an existing comment.
/// </summary>
/// <param name="Body">The raw text content of the comment to submit.</param>
public record SetCommentRequest(string Body);
