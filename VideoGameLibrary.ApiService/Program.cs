using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Trace;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Services.IGDB;

// =================================================================================================
// VideoGameLibrary.ApiService - Main Application Entry Point
// =================================================================================================
// In modern .NET (using Top-Level Statements), this file bootstraps the ASP.NET Core web server,
// registers services into the Dependency Injection (DI) container, sets up telemetry and caching,
// and configures the HTTP request processing pipeline (middleware).
// =================================================================================================

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations (health checks, service discovery, metrics)
builder.AddServiceDefaults();

// Configure Redis output cache for high-performance response caching across instances
builder.AddRedisOutputCache("cache");

// Register standard RFC 7807 ProblemDetails middleware for consistent JSON error responses
builder.Services.AddProblemDetails();

// Register OpenAPI / Swagger documentation generation for testing API endpoints
builder.Services.AddOpenApi();

// Register ASP.NET Core API controllers (controllers handle HTTP requests like GET /videogame)
builder.Services.AddControllers();

// Configure Entity Framework Core with SQL Server connection string
var connectionString = builder.Configuration.GetConnectionString("VideoGamesLibraryContext");
builder.Services.AddDbContextFactory<VideoGamesLibraryContext>(
    options => options.UseSqlServer(connectionString)
);

// Register background startup worker that migrates SQL Server and synchronizes initial IGDB lookups
builder.Services.AddHostedService<GameDataSyncService>();

// Register typed HTTP client for talking to the external IGDB REST API
builder.Services.AddHttpClient<IgdbClientService>();

// Configure distributed OpenTelemetry tracing to monitor HTTP requests and responses
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation(options =>
        {
            // Enrich outgoing HTTP telemetry traces with request payload inspection
            options.EnrichWithHttpRequestMessage = (activity, req) => {
                if (req.Content is StringContent || req.Content?.Headers.ContentType?.MediaType == "application/json")
                {
                    activity.SetTag("http.request.body", req.Content.ReadAsStringAsync().Result);
                }
            };
            // Enrich incoming response telemetry traces with response payload inspection
            options.EnrichWithHttpResponseMessage = (activity, res) =>
            {
                activity.SetTag("http.response.body", res.Content.ReadAsStringAsync().Result);
            };
        }));

// Build the configured ASP.NET Core application
var app = builder.Build();

// Configure HTTP request middleware pipeline
app.UseExceptionHandler();

// Expose OpenAPI documentation endpoint in development environment
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Root health probe / welcome route
app.MapGet("/", () => "API service is running. Navigate to /videogame to see sample data.");

// Enable Redis output caching middleware
app.UseOutputCache();

// Map controller routes (attributes like [Route("videogame")] become active URLs)
app.MapControllers();

// Map default .NET Aspire diagnostic endpoints (liveness, readiness probes)
app.MapDefaultEndpoints();

// Start listening for incoming HTTP requests
app.Run();
