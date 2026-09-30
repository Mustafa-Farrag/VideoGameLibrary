namespace VideoGameLibrary.Shared;

// UserId only - Web resolves it to a current username through Identity when
// rendering. AuthorScore is the author's own 1-100 rating for the same game
// (null if they haven't rated it); IsMine is computed from the X-User-Id header.
public record CommentDto(int Id, string UserId, string Body, DateTime CreatedAt, DateTime? EditedAt, int? AuthorScore, bool IsMine);

public record SetCommentRequest(string Body);
