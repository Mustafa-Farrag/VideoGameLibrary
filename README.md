# VideoGameLibrary

A full-stack video game catalog, search, rating, and discussion web application built with **.NET 10**, **ASP.NET Core**, **Blazor Server**, **.NET Aspire**, and **Entity Framework Core**, powered by data from the **Internet Game Database (IGDB)**.

This project is organized into clear architectural layers, making it easy to understand even if you are new to C# and ASP.NET.

---

## 🏛 Solution Architecture

```
VideoGameLibrary/
├── VideoGameLibrary.Shared/          # Shared DTOs and contracts used by both API and Web
├── VideoGameLibrary.ApiService/      # Backend REST API service & database access
├── VideoGameLibrary.Web/             # Interactive Blazor Server web user interface
├── VideoGameLibrary.ServiceDefaults/ # Cross-cutting Aspire telemetry and health checks
└── VideoGameLibrary.AppHost/         # .NET Aspire orchestration host (starts DB, Redis, API, Web)
```

---

## 📦 Projects Breakdown

### 1. `VideoGameLibrary.Shared` (Data Models & Contracts)
Contains lightweight models (DTOs - Data Transfer Objects) shared between the backend API and frontend Web interface.
* [VideoGameDto.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Shared/VideoGameDto.cs): Represents a game's details (title, synopsis, release date, developer, publisher, score, genres, platforms).
* [GameQueryParameters.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Shared/GameQueryParameters.cs): Encapsulates URL search and filter parameters (query text, sorting order, release year filters, genre/platform IDs, pagination).
* [PagedResult.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Shared/PagedResult.cs): Generic container returning a slice of items alongside the total item count for UI pagination.
* [CommentDtos.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Shared/CommentDtos.cs): Models for user comments and comment creation/update payloads.
* [RatingDtos.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Shared/RatingDtos.cs): Models for community rating averages, score histograms (distribution buckets), and score submission payloads.
* [LookupItemDto.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Shared/LookupItemDto.cs): Generic ID/Name pair used for filter dropdown items (genres and platforms).

---

### 2. `VideoGameLibrary.ApiService` (Backend REST API)
Handles data persistence, external communication with IGDB, and business logic.
* [Program.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Program.cs): Startup file configuring SQL Server, Redis output cache, OpenTelemetry tracing, and OpenAPI documentation.
* **Controllers** (HTTP Endpoints):
  * [VideoGameController.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Controllers/VideoGameController.cs): Search/filter games, view individual game details, batch fetch games, and serve cached cover art.
  * [RatingController.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Controllers/RatingController.cs): Fetch game rating summaries/histograms, submit 1-100 scores, and remove ratings.
  * [CommentController.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Controllers/CommentController.cs): Paginated comment threads, posting new comments, and author-authorized editing/deleting.
  * [FavoriteController.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Controllers/FavoriteController.cs): Manage user bookmarks (favorites list).
  * [LookupController.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Controllers/LookupController.cs): Cached genre and platform lists for UI filter dropdowns.
  * [AccountDataController.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Controllers/AccountDataController.cs): Deletes all user data (favorites, ratings, comments) upon account deletion.
* **Services**:
  * [IgdbClientService.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Services/IGDB/IgdbClientService.cs): Communicates with the external IGDB REST API using Twitch OAuth2 and Apicalypse syntax.
* **Data & Models**:
  * [VideoGamesLibraryContext.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Data/VideoGamesLibraryContext.cs): Entity Framework Core DbContext mapping database tables and indexes.
  * [GameDataSyncService.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Data/GameDataSyncService.cs): Background worker that runs migrations and seeds initial lookups on startup.
  * [Models](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models): Database entities for [Comment](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Comment.cs), [Favorite](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Favorite.cs), [Rating](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Rating.cs), [CoverImage](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/CoverImage.cs), [Genre](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Genre.cs), [Platform](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Platform.cs), [Publisher](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Publisher.cs), and [Developer](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.ApiService/Models/Developer.cs).

---

### 3. `VideoGameLibrary.Web` (Frontend Blazor Application)
The web user interface rendered with Blazor Server and styled with Tailwind CSS.
* [Program.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/Program.cs): Sets up Blazor Interactive Server mode, ASP.NET Core Identity authentication, and image reverse proxy routing (`/covers/{imageId}`).
* [VideoGameApiClient.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/VideoGameApiClient.cs): Strongly-typed C# client that calls the backend `ApiService` over HTTP using .NET Aspire service discovery.
* [UserNameResolver.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/UserNameResolver.cs): Resolves user IDs into usernames for display in comment feeds with thread-safe scoped DbContext instances.
* **Data**:
  * [ApplicationDbContext.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/Data/ApplicationDbContext.cs): Manages user credentials, logins, and passwords using ASP.NET Core Identity.
  * [ApplicationUser.cs](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/Data/ApplicationUser.cs): Extended user identity entity.
* **Pages & Components**:
  * [GameBrowser.razor](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/Components/Pages/VideoGamePages/GameBrowser.razor): Catalog grid with live search, filters sidebar (genres, platforms, years), sorting, pagination, and quick favorite toggling.
  * [GameDetails.razor](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/Components/Pages/VideoGamePages/GameDetails.razor): Game synopsis, release info, interactive star rating widget, score breakdown histogram, and live comment/review thread with editing and deleting.
  * [Favorites.razor](file:///g:/Dev/Tutorial/C%23/VideoGameLibrary/VideoGameLibrary.Web/Components/Pages/Favorites.razor): Authenticated user's bookmarked games grid.

---

## 💡 Concepts for Newcomers to C# & ASP.NET Core

1. **What is a DTO (Data Transfer Object)?**
   * A class designed purely to carry data over the network between server and client without revealing internal database tables.
2. **What is Entity Framework Core (EF Core) & DbContext?**
   * An Object-Relational Mapper (ORM) that lets developers query and save database records using C# code (`db.Games.Where(...)`) instead of writing raw SQL statements manually.
3. **What is Dependency Injection (DI)?**
   * ASP.NET Core automatically provides required objects (like database contexts or HTTP clients) to constructors instead of classes creating them with `new`.
4. **What is Blazor Server?**
   * A web framework where C# runs on the server, and UI updates are streamed to the browser in real time over a persistent WebSocket connection.
5. **What is .NET Aspire?**
   * An orchestration framework that connects and runs microservices (Web frontends, APIs, Redis caches, SQL Server databases) together seamlessly during development and deployment.