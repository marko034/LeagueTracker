# AGENTS.md

Two independent roots: `LeagueTracker/` (.NET 10 backend) and `league-tracker-client/` (Angular 21.2 frontend). See `README.md` for the full architecture/auth/upload design; some of its specifics are stale — trust the notes below.

## Layout
- `LeagueTracker/LeagueTracker.slnx` (README says `.sln`, stale): `Domain` (entities) → `Application` (DTOs, interfaces, exceptions, `RoundRobinScheduler`, image helpers) → `Infrastructure` (DbContext, EF migrations, services, Identity) → `Api` (controllers, `/hubs/matches`, exception handler, hosted services); `Tests` is xUnit.
- `league-tracker-client/`: standalone Angular app with lazy routes and SCSS; UI strings and seeded names are in Serbian. No CI, root manifest, linters, or test runner config at the repo root.

## Commands
- Backend tests (no DB needed): `dotnet test LeagueTracker/LeagueTracker.slnx` (20 unit tests). Focus one suite with `--filter FullyQualifiedName~TableTennisStandingsCalculatorTests`.
- Backend run: `cd LeagueTracker/LeagueTracker.Api && dotnet run` → `http://localhost:5296`; OpenAPI/Scalar UI at `/scalar/v1` in Development.
- EF Core (run from `LeagueTracker/LeagueTracker.Api`): `dotnet ef database update --project ../LeagueTracker.Infrastructure --startup-project .`; add migrations the same way with `migrations add <Name>`. Migrations and `LeagueTrackerDbContextModelSnapshot.cs` live in `Infrastructure`. Global `dotnet-ef` is 5.0.17 vs EF Core 10.0.12 (warns but works; upgrade to 10.x before adding migrations).
- Frontend: `cd league-tracker-client && npm ci && npm start` → `http://localhost:4200`. Use `npm run ng -- <args>` if global `ng` is blocked by PowerShell; `npm run build` is production by default.
- Frontend tests: `npm test` / `ng test` (Vitest via `@angular/build:unit-test`, jsdom) **currently fails to compile** because generated `src/app/services/*.spec.ts` files import renamed/deleted symbols. Pass `--watch=false` for a single run once fixed.

## Setup & runtime gotchas
- `Jwt:Key` (>=32 chars) is required on startup (`ValidateOnStart`) and absent from `appsettings.json`: set `dotnet user-secrets set "Jwt:Key" "..."` in `LeagueTracker/LeagueTracker.Api` or set `Jwt__Key` env var.
- `appsettings.json` contains a machine-specific connection string (`DESKTOP-2PVBVEB\SQLEXPRESS`); override `ConnectionStrings__DefaultConnection` (user secrets/env) on other machines, then run `dotnet ef database update`.
- `Program.cs` runs `DbSeeder` on every startup, so SQL Server must be reachable. Actual seeds: sport `"Stoni tenis"`, league `"Prva Liga"`, season `"2025/26"`, admin account (credentials are in `DbSeeder`; don't copy them into docs or output).
- `StandingsCalculatorFactory` and `PlayerStatsCalculatorFactory` match `SportName` by exact string `"Stoni tenis"`; adding a sport requires calculators with the exact `Sport.Name` plus DI registration in `Program.cs`, otherwise `NotSupportedException` (400).
- Frontend dev URLs are in `league-tracker-client/src/environments/environment.development.ts` (`apiBaseUrl`/`mediaBaseUrl` = `http://localhost:5296`); production `environment.ts` has a placeholder domain. CORS hardcodes `http://localhost:4200`.
- Uploads are written to `LeagueTracker/LeagueTracker.Api/wwwroot/uploads` as `{guid}.webp` + `{guid}_sm.webp`; DB stores the relative `/uploads/{guid}.webp`. `OrphanedUploadsCleaner` deletes unreferenced files after a 24 hours grace period on a 6 hours loop (README says 24 h, stale). Local untracked upload files exist here — don't commit them.

## Conventions
- Business logic lives in `Infrastructure/Services`; controllers are thin with no `try/catch`. `GlobalExceptionHandler` maps `ForbiddenOperationException` → 403, `BusinessRuleException`/`NotSupportedException` → 400, everything else → logged 500, all as `{ "error": "..." }`.
- Only verified matches affect standings/stats; winners and scores are derived from sets/games rather than stored. SignalR group per season is `season-{seasonId}`; client refresh token lives in an `httpOnly` cookie scoped to `/api/Auth` while the access token stays in memory.

## Rules
- Domain must not depend on Infrastructure or Api.
- Run `dotnet build` and `dotnet test` after backend changes.
- Never read or print user secrets.
- Do not commit; I review and commit myself.
- Prefer free libraries with permissive licenses.