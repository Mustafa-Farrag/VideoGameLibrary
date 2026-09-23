using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Trace;
using VideoGameLibrary.ApiService.Data;
using VideoGameLibrary.ApiService.Services.IGDB;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

builder.AddRedisOutputCache("cache");

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddControllers();

var connectionString = builder.Configuration["ConnectionString"];
builder.Services.AddDbContextFactory<VideoGamesLibraryContext>(
    options => options.UseSqlServer(connectionString)
);

builder.Services.AddHostedService<GameDataSyncService>();
builder.Services.AddHttpClient<IgdbClientService>();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation(options =>
        {
            options.EnrichWithHttpRequestMessage = (activity, req) => {
                if (req.Content is StringContent || req.Content?.Headers.ContentType?.MediaType == "application/json")
                {
                    activity.SetTag("http.request.body", req.Content.ReadAsStringAsync().Result);
                }
            };
            options.EnrichWithHttpResponseMessage = (activity, res) =>
            {
                activity.SetTag("http.response.body", res.Content.ReadAsStringAsync().Result);
            };
        }));

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", () => "API service is running. Navigate to /videogame to see sample data.");

app.UseOutputCache();
app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
