<div align="center">

# 🎮 VideoGameLibrary

**Browse, rate, and discuss video games — powered by live data from IGDB.**

[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Aspire](https://img.shields.io/badge/.NET-Aspire-6C3FC5)](https://learn.microsoft.com/dotnet/aspire/)
[![Blazor](https://img.shields.io/badge/Blazor-Server-512BD4?logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![EF Core](https://img.shields.io/badge/EF%20Core-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)](https://learn.microsoft.com/ef/core/)
[![Redis](https://img.shields.io/badge/Redis-Output%20Cache-DC382D?logo=redis&logoColor=white)](https://redis.io/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind-CSS-06B6D4?logo=tailwindcss&logoColor=white)](https://tailwindcss.com/)

</div>

---

## 📸 Screenshots

<p align="center">
  <img src="Screenshots/01-catalog-dark.png" alt="Game catalog in dark mode, sorted by rating" width="100%">
  <br><sub><b>Catalog</b>: live IGDB search with sorting and paging (dark mode)</sub>
</p>

<table>
  <tr>
    <td width="50%">
      <img src="Screenshots/04-filters-panel.png" alt="Filters slide-over panel">
      <br><sub><b>Filters</b>: genres, platforms, minimum rating count, and release years</sub>
    </td>
    <td width="50%">
      <img src="Screenshots/05-active-filters.png" alt="Catalog with active filter chips">
      <br><sub><b>Active filters</b>: removable chips and a descriptive page title</sub>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="Screenshots/06-game-details.png" alt="Game details page for Elden Ring">
      <br><sub><b>Game details</b>: credits, genres, platforms, and synopsis</sub>
    </td>
    <td width="50%">
      <img src="Screenshots/07-ratings-and-comments.png" alt="Community score, rating slider, and comment thread">
      <br><sub><b>Ratings and comments</b>: community score, histogram, 1-100 slider, and threads</sub>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="Screenshots/02-favorites-light.png" alt="Favorites page in light mode">
      <br><sub><b>Favorites</b>: your bookmarked games (light mode)</sub>
    </td>
    <td width="50%">
      <img src="Screenshots/03-catalog-sorting.png" alt="Catalog sorted by release date ascending">
      <br><sub><b>Sorting</b>: by rating, release date, or name, ascending or descending</sub>
    </td>
  </tr>
</table>

---

## ✨ Features

| | |
|---|---|
| 🔎 **Live catalog search** | Every game is fetched live from IGDB. Search by title (every word must match, any order), sort by score, release date, or name, and paginate. |
| 🎛 **Powerful filters** | Multi-select genres and platforms, release-year range, and a minimum rating-count threshold. Genre and platform badges on a game page deep-link into the filtered catalog. |
| ⭐ **Community ratings** | Rate any game from **1 to 100** (the same scale as IGDB). One rating per user per game, with a community average and a score histogram on the game page. |
| 💬 **Comments** | Paginated comment threads with inline edit and delete, a 1,000-character limit, and the author's score shown next to their comment. |
| ❤️ **Favorites** | Bookmark games and view them on a personal favorites page. |
| 🔐 **Accounts** | ASP.NET Core Identity with cookie auth: register, log in, change password, and delete your account (which also wipes your favorites, ratings, and comments). |
| 🌗 **Modern UI** | Tailwind-styled interface with a dark mode toggle and a collapsible sidebar. |
| ⚡ **Fast** | Redis output caching, plus a database-backed cache for cover art served through a local `/covers/{imageId}` proxy. |

---

## 🏗 Architecture

```mermaid
flowchart LR
    Browser([Browser]) --> Web["Web<br/>Blazor Server + Identity"]
    Web -- "HTTP (Aspire service discovery)" --> Api["ApiService<br/>REST + EF Core"]
    Api --> SQL[(SQL Server)]
    Api --> Redis[(Redis<br/>output cache)]
    Api -- "Twitch OAuth + Apicalypse" --> IGDB{{IGDB API}}
    Web --> SQL
    Host["AppHost<br/>Aspire orchestration"] -. starts .-> Web
    Host -. starts .-> Api
    Host -. starts .-> Redis
```

**Data approach:** games are **never stored locally**. They are always fetched live from IGDB. The database only holds:

- lookup caches: `Genre`, `Platform`, `Publisher`, `Developer` (keyed by IGDB ID) and `CoverImage` bytes
- user data: favorites, ratings, comments, and Identity accounts

---

## 📁 Solution Layout

```
VideoGameLibrary/
├── VideoGameLibrary.AppHost/           # Aspire orchestration (Redis, ApiService, Web)
├── VideoGameLibrary.ServiceDefaults/   # Shared telemetry, health checks, service discovery
├── VideoGameLibrary.Shared/            # DTOs and contracts shared by API and Web
├── VideoGameLibrary.ApiService/        # REST API, EF Core, IGDB integration
└── VideoGameLibrary.Web/               # Blazor Server UI and Identity
```

<details>
<summary><b>📦 VideoGameLibrary.Shared</b>: DTOs and contracts</summary>

| File | Purpose |
|---|---|
| `VideoGameDto.cs` | Game details: title, summary, release date, developer, publisher, rating, genres, platforms |
| `GameQueryParameters.cs` | Search text, sorting, year range, genre/platform IDs, rating-count minimum, pagination |
| `PagedResult.cs` | Generic page of items plus the total count |
| `CommentDtos.cs` | Comment read and create/update payloads |
| `RatingDtos.cs` | Rating summary, histogram buckets, and score submission |
| `LookupItemDto.cs` | ID/name pair for filter dropdowns |

</details>

<details>
<summary><b>🧩 VideoGameLibrary.ApiService</b>: backend</summary>

**Controllers**

| Controller | Responsibility |
|---|---|
| `VideoGameController` | Search and filter games, game details, batch fetch, cached cover art |
| `RatingController` | Rating summary and histogram, submit 1-100 scores, remove a rating |
| `CommentController` | Paginated threads, post, and author-only edit/delete |
| `FavoriteController` | Add, remove, and list favorites |
| `LookupController` | Cached genre and platform lists |
| `AccountDataController` | Deletes all of a user's data on account deletion |

**Services and data**

- `IgdbClientService`: Twitch OAuth2 client-credentials flow (token cached and refreshed behind a semaphore), Apicalypse query builder, cover download from the IGDB CDN.
- `VideoGamesLibraryContext`: EF Core `DbContext`.
- `GameDataSyncService`: background service that applies migrations and seeds genres and platforms from IGDB on startup.

</details>

<details>
<summary><b>🖥 VideoGameLibrary.Web</b>: frontend</summary>

| File | Purpose |
|---|---|
| `Program.cs` | Interactive Server rendering, Identity, and the `/covers/{imageId}` image proxy |
| `VideoGameApiClient.cs` | Typed HTTP client for the API, using Aspire service discovery |
| `UserNameResolver.cs` | Resolves user IDs to display names for comment threads |
| `Data/ApplicationDbContext.cs` | Identity store |
| `Pages/VideoGamePages/GameBrowser.razor` | Catalog grid, search, filters slide-over, sorting, pagination |
| `Pages/VideoGamePages/GameDetails.razor` | Game info, IGDB and community scores, rating slider, comments |
| `Pages/Favorites.razor` | The signed-in user's favorites |
| `Components/Account/**` | Register, login, and account management pages |

</details>

---

## 🚀 Getting Started

There are two ways to run the project: **Docker** (one command, nothing else to install or configure) or **from source** with the Aspire AppHost.

### Option A: Docker (quickest)

Runs the whole stack (Web, ApiService, SQL Server, and Redis) in containers.

#### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop) (or any engine with Compose v2), **running**
- [.NET 11 SDK](https://dotnet.microsoft.com/download) (used to build the container images)
- Free IGDB / Twitch API credentials: create an app in the [Twitch developer console](https://dev.twitch.tv/console/apps) (OAuth redirect URL `http://localhost`), then copy the **Client ID** and generate a **Client Secret**. See the [IGDB docs](https://api-docs.igdb.com/#account-creation) for details.

#### Steps

```bash
git clone https://github.com/Mustafa-Farrag/VideoGameLibrary.git
cd VideoGameLibrary

./run.sh      # Linux, macOS, or Git Bash
./run.ps1     # Windows PowerShell
```

On the first run the script:

1. checks that Docker and the .NET SDK are available
2. asks for your Twitch **Client ID** and **Client Secret**
3. generates random database and cache passwords and saves everything to a git-ignored `.env` file
4. builds the `ApiService` and `Web` container images
5. starts all containers and waits until the site responds

When it finishes, open **<http://localhost:8080>**. The very first start takes a few minutes, because the API applies migrations and seeds genres and platforms from IGDB.

| Command | What it does |
|---|---|
| `./run.sh` | Build and start everything (also the way to apply code changes) |
| `./run.sh logs` | Follow the container logs |
| `./run.sh down` | Stop the containers (the database is kept) |
| `./run.sh reset` | Stop the containers and **delete the database volume** |

Use `./run.ps1` with the same arguments on Windows PowerShell.

**Good to know**

- **Port 8080 already in use?** Pick another one: `WEB_HOST_PORT=9090 ./run.sh` (PowerShell: `$env:WEB_HOST_PORT = 9090; ./run.ps1`).
- **Skip the prompts** (CI or scripts): `TWITCH_CLIENT_ID=<id> TWITCH_CLIENT_SECRET=<secret> ./run.sh`.
- **Changed your credentials?** Edit `.env` (or delete it to be prompted again), then rerun the script.
- `.env` holds your secrets and generated passwords. Never commit it. `.env.example` documents every value if you prefer to set it up by hand.

### Option B: Run from source (development)

#### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- A container runtime such as Docker Desktop or Podman (Aspire runs Redis in a container)
- A SQL Server instance (LocalDB, Docker, or remote)
- Free [IGDB / Twitch API credentials](https://api-docs.igdb.com/#account-creation)

#### 1. Clone

```bash
git clone https://github.com/Mustafa-Farrag/VideoGameLibrary.git
cd VideoGameLibrary
```

#### 2. Configure secrets

```bash
# IGDB / Twitch credentials (ApiService)
dotnet user-secrets set "IGDB:ClientId"     "<twitch-client-id>"     --project VideoGameLibrary.ApiService
dotnet user-secrets set "IGDB:ClientSecret" "<twitch-client-secret>" --project VideoGameLibrary.ApiService

# SQL Server connection string (same value for both projects)
dotnet user-secrets set "ConnectionStrings:VideoGamesLibraryContext" "<sql-server-connection-string>" --project VideoGameLibrary.ApiService
dotnet user-secrets set "ConnectionStrings:VideoGamesLibraryContext" "<sql-server-connection-string>" --project VideoGameLibrary.Web
```

#### 3. Run

```bash
dotnet run --project VideoGameLibrary.AppHost
```

The Aspire dashboard opens with every resource and its endpoint. On first start the API applies migrations and seeds genres and platforms from IGDB, so give it a few seconds before browsing.

---

## 🧰 Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 11, ASP.NET Core |
| UI | Blazor Server (interactive + streaming rendering), Tailwind CSS (CDN) |
| API | ASP.NET Core controllers, OpenAPI |
| Data | EF Core, SQL Server |
| Caching | Redis output cache |
| Auth | ASP.NET Core Identity (cookie) |
| Orchestration | .NET Aspire (service discovery, health checks, OpenTelemetry) |
| External data | IGDB API via Twitch OAuth2 |

---

## 📄 License

See [LICENSE.txt](LICENSE.txt).

<div align="center">

Game data provided by <a href="https://www.igdb.com/">IGDB</a>.

</div>
