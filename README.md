# LeagueTracker

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-20-DD0031?logo=angular&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927?logo=microsoftsqlserver&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-real--time-0078D4)

A full-stack web application for running and following amateur sports leagues. It is built around **table tennis**, where a team match consists of several singles and doubles games, but the standings and statistics logic is pluggable, so other sports can be added without touching the rest of the system.

## Features

### For everyone (no login)

- Switch between leagues and seasons
- Teams and players with logos and photos
- Player profiles: season and career statistics, win-rate charts, recent form
- League table and player statistics. The columns come from the API, so they adapt to the sport
- Fixtures and results
- Announcements board
- **Live updates:** tables and match lists refresh by themselves when a result is verified

### Competitors (login)

- Record the results of matches they play in: games (singles or doubles) with set scores
- Finalize a match, which sends it to an admin for verification

### Admins

- Review and **verify** submitted results. Only verified matches count towards tables and statistics
- Manage leagues, seasons, teams, players and matches (create, edit, delete, reset a result)
- Register teams for a season and players into a team roster
- Upload team logos and player photos
- Publish announcements

## Tech stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API, Entity Framework Core (code-first, migrations) |
| Database | SQL Server |
| Auth | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens in an `httpOnly` cookie |
| Real-time | SignalR (one group per season) |
| API docs | Built-in OpenAPI with the Scalar UI |
| Images | NetVips (libvips): WebP re-encoding and resizing |
| Frontend | Angular 20: standalone components, signals, new control flow, lazy-loaded routes, reactive forms, SCSS |
| UI libraries | Chart.js (charts), flatpickr (date and time picker) |
| Tests | xUnit |

## Architecture

```mermaid
flowchart LR
    Client["Angular client"] -->|"REST + SignalR"| Api["LeagueTracker.Api<br/>controllers, hubs, error handling"]
    Api --> Application["LeagueTracker.Application<br/>DTOs, interfaces, business exceptions"]
    Api --> Infrastructure["LeagueTracker.Infrastructure<br/>EF Core, services, Identity"]
    Infrastructure --> Application
    Application --> Domain["LeagueTracker.Domain<br/>entities"]
    Infrastructure --> DB[("SQL Server")]
```

The backend is a **modular monolith** in four layers. Dependencies point inwards: `Domain` knows nothing about the other layers, and `Application` defines the interfaces that `Infrastructure` and `Api` implement (`ITokenService`, `IMatchNotifier`, `IFileStorage`, `IImageService`). Business logic therefore does not depend on EF Core, ASP.NET or the file system.

### Key design decisions

- **Persistent identities, per-season participation.** `Team` and `Player` exist once. `TeamSeason` and `PlayerRegistration` record who plays where in which season. This gives team history across seasons, player statistics per season or for a whole career, and transfers between teams, without re-creating anyone each season.
- **Derived data instead of stored data.** The winner of a game comes from its sets, the score of a match from its games, and the tables from verified matches. There is one source of truth, so the numbers cannot drift apart.
- **Strategy pattern per sport.** `IStandingsCalculator` and `IPlayerStatsCalculator` have one implementation per sport. A factory picks the right one from the sport's name, and the DI container injects all registered implementations. Adding a sport means adding classes, not editing existing code.
- **Server-driven statistics tables.** The API returns the column definitions together with the rows (`Dictionary<string, int>` per player), and the Angular table renders whatever columns it receives.
- **Result verification workflow.** `Scheduled` → `InProgress` → `AwaitingVerification` → `Verified`. A competitor can only record games of matches they play in, and only an admin can verify. `Disputed` is reserved for a future dispute flow.
- **Deliberate delete behaviour.** `Restrict` for core entities (no accidental cascades through a whole league), `Cascade` for owned children (a match deletes its games and sets), `SetNull` for optional links.
- **Centralised error handling.** A single `IExceptionHandler` maps `ForbiddenOperationException` to 403, business-rule and unsupported-operation errors to 400, and everything else to a logged 500. Controllers contain no `try/catch`.
- **Hardened authentication.** See [Authentication](#authentication-and-authorization).
- **Safe uploads.** See [Image uploads](#image-uploads).

## Domain model

```mermaid
erDiagram
    SPORT ||--o{ LEAGUE : has
    LEAGUE ||--o{ SEASON : has
    LEAGUE |o--o{ ANNOUNCEMENT : "optional"
    SEASON ||--o{ TEAM_SEASON : "registers"
    TEAM ||--o{ TEAM_SEASON : "plays in"
    TEAM_SEASON ||--o{ PLAYER_REGISTRATION : "roster"
    PLAYER ||--o{ PLAYER_REGISTRATION : "registered as"
    SEASON ||--o{ MATCH : schedules
    TEAM ||--o{ MATCH : "home or away"
    MATCH ||--o{ GAME : contains
    GAME ||--o{ GAME_SET : "has sets"
    PLAYER ||--o{ GAME : plays
```

A **match** is played between two teams. It consists of **games** (singles with one player per side, doubles with two), and every game consists of **sets** with a score. The match result is the number of games each team won.

## Getting started

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 20.19+ (or 22.12+) and the Angular CLI: `npm install -g @angular/cli`
- SQL Server (Express, Developer or LocalDB)
- The EF Core tool: `dotnet tool install --global dotnet-ef`

### 1. Backend

```bash
cd LeagueTracker.Api

# Secret used to sign JWTs (at least 32 characters). Never commit it.
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "replace-with-a-long-random-secret-of-32+-chars"

# Create the database
dotnet ef database update --project ../LeagueTracker.Infrastructure --startup-project .

# Run the API
dotnet run
```

Set the connection string in `appsettings.json` (or in user secrets) before running the migration. For example:

```
Server=localhost\SQLEXPRESS;Database=LeagueTrackerDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

`TrustServerCertificate=True` is for local development only.

### 2. Frontend

```bash
cd league-tracker-client
npm install
ng serve
```

API and media addresses are in `src/environments/environment.development.ts` (`apiBaseUrl`, `mediaBaseUrl`). The API allows requests from `http://localhost:4200`.

### First run

| What | Address |
|---|---|
| Angular client | http://localhost:4200 |
| API | http://localhost:5296 (see `Properties/launchSettings.json`) |
| API explorer (Scalar) | http://localhost:5296/scalar/v1 |

On startup the API seeds the roles (`Admin`, `Competitor`), one sport (table tennis), one league and one season, and an admin account (see `DbSeeder`):

```
admin@leaguetracker.local / ChangeMe123!
```

Change this password immediately, and do not keep a default admin in any real deployment.

There is no self-service registration screen yet. Competitor accounts are created with `POST /api/Auth/register` (optionally with a `playerId` linking the account to a player).

## Configuration

| Key | Description | Default |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string | none |
| `Jwt:Key` | Signing secret (user secrets, or the `Jwt__Key` environment variable) | none |
| `Jwt:Issuer`, `Jwt:Audience` | Token issuer and audience | none |
| `Jwt:ExpiryMinutes` | Access token lifetime | `15` |
| `Jwt:RefreshTokenDays` | Refresh token inactivity window (sliding) | `7` |
| `Jwt:AbsoluteSessionDays` | Hard cap on a login session, no matter how often it is refreshed | `30` |

## API overview

Browse and try everything in the Scalar UI. Main groups:

| Area | Endpoints |
|---|---|
| Auth | `POST /api/Auth/register` · `login` · `refresh` · `logout` · `logout-all` |
| Seasons and leagues | `GET /api/Seasons` · `POST /api/Seasons` · `GET /api/Leagues` · `POST /api/Leagues` |
| Teams | `GET /api/Teams?seasonId=` · `GET /{id}` · `GET /{id}/history` · `POST` · `PUT /{id}` · `DELETE /{id}` · `POST` and `DELETE /{id}/seasons/{seasonId}` |
| Players | `GET /api/Players?teamId=&seasonId=` · `GET /{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` · `POST` and `DELETE /{id}/register` |
| Matches | `GET /api/Matches?seasonId=` · `GET /{id}` · `GET /awaiting-verification` · `POST` · `POST /{id}/reset` · `DELETE /{id}` |
| Games and results | `POST /api/Games` · `POST /api/Games/finalize-match/{id}` · `POST /api/Games/verify-match/{id}` |
| Tables and statistics | `GET /api/Standings?seasonId=` · `GET /api/PlayerStats?seasonId=` · `GET /api/PlayerStats/player/{id}?seasonId=` |
| Announcements | `GET /api/Announcements` · `POST` · `DELETE /{id}` |
| Uploads | `POST /api/Uploads/image` |
| Real-time | SignalR hub at `/hubs/matches` |

## Authentication and authorization

| Role | Can do |
|---|---|
| Anonymous | Read everything that is public (teams, players, tables, fixtures, announcements) |
| Competitor | Record games and finalize matches **they play in** |
| Admin | Everything above, plus verify results and manage all data and uploads |

How a session works:

1. **Login** returns a short-lived JWT access token in the response body and sets a refresh token in an `httpOnly`, `SameSite=Strict` cookie scoped to `/api/Auth`.
2. The Angular app keeps the access token **in memory only** (not in `localStorage`), and an interceptor attaches it to every request.
3. A timer refreshes the token a minute before it expires. If a request still gets a 401, the interceptor refreshes once and **retries the request**. Parallel refreshes share a single call.
4. Refresh tokens are **single-use** (rotation). The database stores only a **hash** of each token. Every login starts a token *family*, and presenting an already-used token revokes that family.
5. Consuming a token is an atomic conditional `UPDATE` inside a transaction, so two simultaneous requests cannot both succeed.
6. `AbsoluteSessionDays` caps a session even if it is refreshed continuously. Logout ends the current device only, and `logout-all` ends every session.
7. On page load the app silently calls `refresh`, so a valid cookie keeps you signed in.

In production the client and API must be on the same *site* (for example `app.example.com` and `api.example.com`) so that the `SameSite=Strict` cookie is sent.

## Real-time updates

The hub at `/hubs/matches` has one group per season. The client joins the group of the selected season (and re-joins after a reconnect). When a match is finalized, verified, reset or deleted, the server sends `MatchUpdated { matchId, seasonId }` to that group, and open tables and match lists reload themselves.

## Image uploads

Uploaded files are never stored as received:

1. **Size** is limited to 5 MB (the request is rejected early).
2. The **file signature** (magic bytes) is checked, so the extension and `Content-Type` sent by the client are ignored.
3. The **dimensions** are read from the header and limited (a small PNG that expands to gigabytes is rejected before decoding).
4. The image is **re-encoded** to WebP. This strips EXIF data such as GPS location and removes anything appended to the file.
5. Two sizes are stored: `{guid}.webp` (up to 512 px) and `{guid}_sm.webp` (up to 96 px). The database holds one **relative** path, `/uploads/{guid}.webp`, and the client builds the full address from a configurable `mediaBaseUrl`, so moving to a CDN is a config change.
6. Replaced or removed images are deleted after the database save. A background job also removes **orphaned** uploads (files that no record references and that are older than 24 hours).

Storage sits behind `IFileStorage`, so the local disk can be replaced by blob storage without touching the rest of the code.

## Adding another sport

1. Create a `Sport` whose name is, for example, `Football`.
2. Implement `IStandingsCalculator` (scoring rules and ordering) and `IPlayerStatsCalculator` (columns such as goals and assists) with a matching `SportName`.
3. Register both in DI.

The API, tables and Angular pages work without further changes, because the columns come from the server. The match entities (matches, games, sets) are currently modelled for racket-style sports, so a sport with a single score per match may need a simpler way to record results.

## Tests

```bash
dotnet test
```

Covered so far: the table tennis standings calculator, the player statistics calculator, and the image signature detection.

## Project structure

```
LeagueTracker/
├── LeagueTracker.Domain/           entities
├── LeagueTracker.Application/      DTOs, interfaces, exceptions, shared helpers
├── LeagueTracker.Infrastructure/   DbContext, configurations, migrations, services, Identity
├── LeagueTracker.Api/              controllers, SignalR hub, error handling, hosted services
├── LeagueTracker.Tests/            xUnit tests
├── league-tracker-client/          Angular app
│   └── src/app/
│       ├── components/             pages, the admin area (nested routes), shared widgets
│       ├── services/               API, auth and SignalR services
│       ├── guards/  interceptors/  pipes/  models/  utils/
└── LeagueTracker.sln
```

If your Angular app lives somewhere else, adjust the paths above.

## Troubleshooting

| Problem | Fix |
|---|---|
| `ng` is blocked by PowerShell ("running scripts is disabled") | `Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser` |
| "The certificate chain was issued by an authority that is not trusted" | Add `TrustServerCertificate=True` to the connection string (development only) |
| `Keyword not supported: 'multipleactiveresultssets'` | Check the spelling: `MultipleActiveResultSets` |
| CORS errors in the browser | Restart the API fully. The allowed origin is `http://localhost:4200` |
| Logo and photo images do not load | Check that `mediaBaseUrl` in the environment file points to the API |
| Signed out after reload | The refresh cookie is only sent to `/api/Auth` on the same site, so check the API address and the cookie in the browser's dev tools |

## Roadmap

- A second sport (for example football) to prove the plug-in model
- A dispute flow for results (the `Disputed` status already exists)
- Self-service registration and linking an account to a player
- Server-side pagination and search for large lists
- Integration tests (`WebApplicationFactory`) and Angular tests
- Docker Compose and a CI pipeline
- Cleanup of expired refresh tokens, and a list of signed-in devices
- Login rate limiting
- Blob storage for uploads
- Localisation (the interface is currently in Serbian)

## License

Add the license of your choice here (for example MIT).

---

Built by Marko Ilić.
