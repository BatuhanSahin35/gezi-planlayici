# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Gezi Planlayıcı ("trip planner") — a two-project repo with an ASP.NET Core Web API backend and a
React + TypeScript (Vite) frontend, kept as independent projects (no `.sln`, no shared package/workspace
config) in `backend/` and `frontend/`.

## Commands

### Backend (`backend/`, .NET 9, project `GeziPlanlayici.Api`)
```
dotnet build                        # build
dotnet run --launch-profile http    # run on http://localhost:5094 (no dev cert needed)
dotnet run --launch-profile https   # run on https://localhost:7232 (requires `dotnet dev-certs https --trust`)
```
### Backend tests (`tests/GeziPlanlayici.Api.Tests/`, xUnit)
```
cd tests/GeziPlanlayici.Api.Tests
dotnet test                                          # all tests
dotnet test --filter "FullyQualifiedName~TripPlanner" # subset
```
The test project lives outside `backend/` on purpose: the Web SDK globs every `.cs` file under the
project folder, so a nested test project would be compiled into the API. The API grants
`InternalsVisibleTo` to the tests (for `internal` helpers like `CityKeyNormalizer`), and `Program.cs` ends
with `public partial class Program;` for `WebApplicationFactory<Program>`. Integration tests
(`Integration/GeziApiFactory`) force mock mode and point SQLite at a temp file, so they never touch the
local `gezi.db`.

**`backend.sln`:** an IDE (Visual Studio/Rider) may auto-generate this file alongside the `.csproj`. When
both exist, bare `dotnet build`/`dotnet run` fail with `MSB1011` ("multiple project or solution files") —
pass `--project GeziPlanlayici.Api.csproj` (or point at the `.sln`) explicitly.

**Google Places API key:** `/api/attractions` and `/api/restaurants` currently return **hand-written mock
data** (see Architecture below), so no key is needed for local dev. To switch to the real API once you have
a key: set `PlacesProvider:UseMock` to `false` in `appsettings.json`, and set the key via user secrets —
never in `appsettings*.json` (which are committed):
```
dotnet user-secrets set "GooglePlaces:ApiKey" "<API_KEY>"
```
With the flag still `true` (default) and no key set, `/api/attractions`/`/api/restaurants` serve mock data
regardless. If you flip the flag to `false` without a key configured, those endpoints fail at call time
with a clear `InvalidOperationException` (the app still starts fine — see Architecture below for why).

### Frontend (`frontend/`, Node 20, npm)
```
npm install
npm run dev      # Vite dev server on http://localhost:5173
npm run build    # tsc -b && vite build
npm run lint     # eslint .
npx tsc --noEmit -p tsconfig.app.json   # type-check only
```
No test runner is configured yet.

**Node version note:** the environment's Node (20.9.0) is older than what the newest `create-vite`/`eslint`
releases expect (`^20.19`+); this repo's installed versions work fine, but installing new devDependencies
may hit `EBADENGINE` warnings — check `node --version` before assuming a tooling failure is a real bug.

## Architecture

Both apps run as separate dev servers and are wired together for local development only through the
frontend's Vite proxy — there is no shared origin in production yet:

- `backend/Program.cs` defines a named CORS policy (`FrontendCorsPolicy`) whose allowed origins come from
  config (`Cors:AllowedOrigins` in `appsettings.Development.json`, currently `http://localhost:5173`).
  Add any new frontend origin there, not by widening `AllowAnyOrigin`.
- Controllers are routed under `api/[controller]` (e.g. `AttractionsController` → `GET /api/Attractions`).
  Keep new controllers under that `api/` prefix for consistency with the proxy rule below.
- `frontend/vite.config.ts` proxies `/api/*` to `http://localhost:5094` during `npm run dev`, so frontend
  code should call relative paths (`/api/...`) rather than hardcoding a backend origin — this sidesteps CORS
  in dev entirely (CORS only actually matters for non-proxied access, e.g. a future production deploy).
- `frontend/src/lib/api.ts` is the single fetch wrapper (`apiGet`), prefixed by `VITE_API_BASE_URL`
  (empty in `.env.development`, meaning "use the proxy"; set to an absolute URL in `.env.example` for the
  non-proxied case). Add new backend calls here rather than calling `fetch` directly from components.
- `frontend/src/vite-env.d.ts` declares the `ImportMetaEnv` shape for `VITE_API_BASE_URL` — extend this
  when adding new `VITE_*` env vars, or TypeScript will reject `import.meta.env.X` access.

### Backend layers (`Controllers → Services → ExternalClients`)

`backend/` follows strict one-way dependency: `Controllers/` → `Services/` (`IAttractionService`,
`IRestaurantService`, `ITripPlannerService`) → `ExternalClients/IPlacesProvider`. Each layer depends on the
previous layer's interface, never its concrete type. `Dtos/` (`AttractionDto`, `RestaurantDto`, `DayPlanDto`,
`TripInput`, `TripPlanRequestDto`) are the shapes shared across all layers and returned directly by
controllers — there is no separate "raw Google" model exposed outside `ExternalClients/GooglePlaces/`.

**`IPlacesProvider` has two interchangeable implementations** (`ExternalClients/`), swapped by a single
`Program.cs` branch reading `PlacesProvider:UseMock` from config — no code change needed to switch:
- `Mock/MockPlacesProvider.cs` (**active by default**) — hand-written realistic data for exactly three
  cities (`Roma`, `Barselona`, `İstanbul`); any other city returns an empty list (200 OK), matching how the
  real API behaves for a no-results query rather than erroring. City lookup goes through
  `NormalizeCityKey`, which manually folds `İ`/`I`/`ı` to `i` before `ToLowerInvariant()` — plain
  `StringComparer.OrdinalIgnoreCase` does **not** match `"istanbul"` against `"İstanbul"` because that fold
  is a Turkish-culture rule, not an ordinal one (verified in-session: this silently returned zero results
  before the fix). Apply the same normalization in any other city-keyed lookup you add.
- `GooglePlaces/GooglePlacesProvider.cs` — real integration, fully implemented but unregistered while
  `UseMock` is `true`. Calls the **Places API (New)** `places:searchText` endpoint (POST, not the legacy
  Places API). Note the relative request URI is `"./places:searchText"`, not `"places:searchText"` — the
  latter gets misparsed by `System.Uri` as a `places://` scheme instead of a path relative to
  `HttpClient.BaseAddress` (a known .NET gotcha whenever a relative path's first segment contains `:`).
  `ExternalClients/GooglePlaces/Models/` holds the internal (not-exposed) records matching Google's JSON
  response; the provider maps them to `Dtos/` records, including deriving `Neighborhood` from
  `addressComponents` (`neighborhood`/`sublocality` types) and `OpenInfo` from `currentOpeningHours`. Its
  `GooglePlacesOptions`/`HttpClient` DI wiring only runs when `UseMock` is `false` (see Commands section for
  the required `GooglePlaces:ApiKey`); the key-missing check happens lazily in that `AddHttpClient` factory
  delegate, not at startup, so a missing key never prevents the app from booting.
- Google error responses (bad key, quota, etc.) become `GooglePlacesApiException`, which
  `Middleware/GooglePlacesExceptionHandler.cs` (`IExceptionHandler`) turns into a `502` `ProblemDetails`
  response — controllers/services never catch Google-specific errors themselves. This only triggers when
  the real provider is active.

`TripPlannerService`'s day-distribution/clustering logic is still an unimplemented stub
(`NotImplementedException`) — out of scope for both the mock and real `IPlacesProvider` work above.
