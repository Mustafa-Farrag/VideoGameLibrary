    using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VideoGameLibrary.Web.Components;
using VideoGameLibrary.Web.Components.Account;
using VideoGameLibrary.Web.Data;
using VideoGameLibrary.Web.Services;

// =================================================================================================
// VideoGameLibrary.Web - Blazor Server & ASP.NET Core Web Application Entry Point
// =================================================================================================
// This file initializes the Web application:
// - Registers Blazor Interactive Server components
// - Configures typed HTTP client to communicate with ApiService using Aspire Service Discovery
// - Sets up ASP.NET Core Identity authentication (cookies, logins, password hasher)
// - Configures middleware for security, caching, routing, and reverse proxy image streaming
// =================================================================================================

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations (health checks, OpenTelemetry, metrics)
builder.AddServiceDefaults();

// Configure Redis output cache for caching Blazor server-rendered pages and responses
builder.AddRedisOutputCache("cache");

// Register Blazor Web App services with Interactive Server mode (WebSocket connection between browser and server)
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register the typed HTTP client for talking to ApiService.
// Uses Aspire service discovery scheme "https+http://" so that calls to "apiservice" automatically resolve to the backend API instance.
builder.Services.AddHttpClient<VideoGameApiClient>(client =>
{
    client.BaseAddress = new("https+http://apiservice");
});

// --- Identity Setup ---
// Configure Entity Framework Core with the shared SQL Server connection string.
// Identity tables (AspNetUsers, etc.) live alongside data tables without conflict.
var connectionString = builder.Configuration.GetConnectionString("VideoGamesLibraryContext");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register ASP.NET Core authorization and cascading authentication state for Blazor components
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Register helper services for username lookups and Blazor Identity management
builder.Services.AddScoped<UserNameResolver>();
builder.Services.AddScoped<BrowseState>();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

// Configure cookie-based authentication for interactive user logins
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

// Configure Core Identity services with ApplicationUser and EF Core storage
builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Register no-op email sender (satisfies Identity DI requirements without needing a real SMTP server)
builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();
// --- End Identity Setup ---

var app = builder.Build();

await MigrateIdentityDatabaseAsync(app);

// Configure error handling and HTTP Strict Transport Security (HSTS) in production
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Redirect all HTTP traffic to HTTPS
app.UseHttpsRedirection();

// Enable authentication and authorization middleware to process user identity cookies
app.UseAuthentication();
app.UseAuthorization();

// Protect Blazor and HTML forms against Cross-Site Request Forgery (CSRF)
app.UseAntiforgery();

// Enable output caching middleware
app.UseOutputCache();

// Map static web assets (CSS stylesheets, JavaScript scripts, icons)
app.MapStaticAssets();

// Map the root Blazor application (App.razor) configured for Interactive Server mode
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Map Identity endpoints (login, register, logout, account management)
app.MapAccountEndpoints();

// Map default .NET Aspire diagnostic endpoints (/health, /alive)
app.MapDefaultEndpoints();

// Endpoint for streaming game covers: serves images from ApiService with long-term cache headers
// so client browsers and CDNs cache cover artwork locally without repeated requests.
app.MapGet("/covers/{imageId}", async (string imageId, VideoGameApiClient client, HttpContext context, CancellationToken ct) =>
{
    var cover = await client.GetCoverAsync(imageId, ct);
    if (!cover.HasValue)
    {
        return Results.NotFound();
    }

    // Cover art never changes once assigned by IGDB, so cache for 1 year (31,536,000 seconds) with immutable flag
    context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";

    return Results.File(cover.Value.Data, cover.Value.ContentType);
});

// Start the web application server
app.Run();


static async Task MigrateIdentityDatabaseAsync(WebApplication app)
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.MigrateAsync();
            return;
        }
        catch (Exception ex) when (attempt < 10)
        {
            app.Logger.LogWarning(ex, "Identity DB migration attempt {Attempt} failed; retrying in 3s...", attempt);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}