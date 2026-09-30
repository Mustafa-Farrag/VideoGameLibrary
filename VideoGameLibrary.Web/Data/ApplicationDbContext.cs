using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace VideoGameLibrary.Web.Data;

// Separate DbContext from ApiService's VideoGamesLibraryContext (different
// tables entirely - AspNetUsers etc.), but points at the same SQL Server
// database since Identity needs to live with the browser-facing project (only
// it can set the auth cookie) while the actual game data stays in ApiService.
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
}
