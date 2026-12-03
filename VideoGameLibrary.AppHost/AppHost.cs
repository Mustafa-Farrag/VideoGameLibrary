var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache");

var apiService = builder.AddDotnetProject("apiservice", "../VideoGameLibrary.ApiService/VideoGameLibrary.ApiService.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache);    

builder.AddDotnetProject("webfrontend", "../VideoGameLibrary.Web/VideoGameLibrary.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
