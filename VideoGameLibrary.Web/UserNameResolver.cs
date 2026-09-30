using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.Web.Data;

namespace VideoGameLibrary.Web.Services;

// Resolves Identity user ids to their current usernames for rendering comments.
// Each call gets its own short-lived scope (and so its own DbContext) instead of
// sharing the circuit-scoped one - a Blazor Server circuit can have overlapping
// async event handlers, and a shared DbContext throws if two queries overlap.
public class UserNameResolver(IServiceScopeFactory scopeFactory)
{
    public async Task<Dictionary<string, string>> GetUserNamesAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.UserName ?? "Unknown user", cancellationToken);
    }
}
