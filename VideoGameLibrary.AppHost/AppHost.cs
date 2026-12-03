var builder = DistributedApplication.CreateBuilder(args);

builder.AddDockerComposeEnvironment("compose");

var sqlPassword = builder.AddParameter("sql-password", secret: true);
var twitchId = builder.AddParameter("twitch-client-id");
var twitchSecret = builder.AddParameter("twitch-client-secret", secret: true);

var sql = builder.AddSqlServer("sql", sqlPassword).WithDataVolume();
var db = sql.AddDatabase("VideoGamesLibraryContext");

var cache = builder.AddRedis("cache");

var apiService = builder.AddDotnetProject("apiservice", "../VideoGameLibrary.ApiService/VideoGameLibrary.ApiService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(db)
    .WithReference(cache)
    .WaitFor(cache)
    .WaitFor(db)
    .WithEnvironment("IGDB__ClientId", twitchId)
    .WithEnvironment("IGDB__ClientSecret", twitchSecret);

builder.AddDotnetProject("webfrontend", "../VideoGameLibrary.Web/VideoGameLibrary.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(db)
    .WithReference(cache)
    .WithReference(apiService)
    .WaitFor(db)
    .WaitFor(apiService);

builder.Build().Run();
