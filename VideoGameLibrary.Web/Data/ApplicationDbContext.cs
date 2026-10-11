using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace VideoGameLibrary.Web.Data;

/// <summary>
/// The database context managing user accounts, logins, passwords, and sessions for ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// Inheriting from <see cref="IdentityDbContext{TUser}"/> automatically configures all the underlying database tables
/// required for authentication (such as <c>AspNetUsers</c>, <c>AspNetUserRoles</c>, <c>AspNetUserClaims</c>).
/// These tables reside in the same SQL Server database as the game data, separated cleanly by EF Core migration history.
/// </remarks>
/// <param name="options">Database options such as SQL Server connection string provided via Dependency Injection.</param>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
