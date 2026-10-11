using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.Web.Data;

namespace VideoGameLibrary.Web.Services;

/// <summary>
/// Helper service that converts user IDs into human-readable usernames for rendering comments and reviews.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why is this needed?</b> When comments are fetched from the ApiService, they only contain the author's <c>UserId</c> GUID.
/// This service queries the Identity <see cref="ApplicationDbContext"/> to find the corresponding display <c>UserName</c>.
/// </para>
/// <para>
/// <b>Why create a short-lived service scope per call?</b>
/// In Blazor Server, user interactions occur over a continuous WebSocket circuit. If a single scoped <see cref="DbContext"/>
/// was shared across concurrent asynchronous Blazor UI events, Entity Framework Core would throw an exception because
/// DbContext instances are not thread-safe. Creating an isolated scope for each query ensures thread safety.
/// </para>
/// </remarks>
/// <param name="scopeFactory">Factory for creating isolated dependency injection service scopes.</param>
public class UserNameResolver(IServiceScopeFactory scopeFactory)
{
    /// <summary>
    /// Looks up usernames for a collection of user IDs in a single batched database query.
    /// </summary>
    /// <param name="userIds">Collection of user ID strings.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A dictionary mapping each user ID to their username (or "Unknown user" if not found).</returns>
    public async Task<Dictionary<string, string>> GetUserNamesAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        // Create an isolated scope and DbContext instance specifically for this query
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.UserName ?? "Unknown user", cancellationToken);
    }
}
