# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Gezi Planlayıcı ("trip planner") — an ASP.NET Core Web API backend (`backend/`), its xUnit test project
(`tests/`), and a React + TypeScript (Vite) frontend (`frontend/`). They are independent projects: no
root-level solution and no shared package/workspace config.

## Commands

### Backend (`backend/`, .NET 9, project `GeziPlanlayici.Api`)
```
dotnet build GeziPlanlayici.Api.csproj                        # build
dotnet run --project GeziPlanlayici.Api.csproj --launch-profile http    # http://localhost:5094
dotnet run --project GeziPlanlayici.Api.csproj --launch-profile https   # https://localhost:7232 (requires `dotnet dev-certs https --trust`)
```
**Why the explicit project:** `backend/backend.sln` (IDE-generated, committed) sits next to the `.csproj`, so
bare `dotnet build`/`dotnet run` fail with `MSB1011` ("multiple project or solution files"). Note that
`dotnet build` takes the project as a positional argument — `dotnet build --project ...` is rejected.

The SQLite database (`gezi.db`, gitignored) is created and migrated automatically at startup
(`Data/DatabaseMigrationExtensions.ApplyMigrationsAsync`, called in `Program.cs`) — no `dotnet ef database
update` needed. When changing `Models/`, add a migration with `dotnet ef migrations add <Name>` (requires the
`dotnet-ef` tool).

**Google Places API key:** with `PlacesProvider:UseMock` set to `true` (the committed default in
`appsettings.json`), `/api/attractions` and `/api/restaurants` serve hand-written mock data and no key is
needed. To use the real API: set `UseMock` to `false` locally (don't commit that change), and set the key
via user secrets — never in `appsettings*.json` (which are committed):
```
dotnet user-secrets set "GooglePlaces:ApiKey" "<API_KEY>"
```
If `UseMock` is `false` without a key configured, those endpoints fail at call time with a clear
`InvalidOperationException` (the app still starts fine — see Architecture below for why).

### Backend tests (`tests/GeziPlanlayici.Api.Tests/`, xUnit)
```
cd tests/GeziPlanlayici.Api.Tests
dotnet test                                           # all tests
dotnet test --filter "FullyQualifiedName~TripPlanner" # subset
```
The test project lives outside `backend/` on purpose: the Web SDK globs every `.cs` file under the
project folder, so a nested test project would be compiled into the API. The API grants
`InternalsVisibleTo` to the tests (for `internal` helpers like `CityKeyNormalizer`), and `Program.cs` ends
with `public partial class Program;` for `WebApplicationFactory<Program>`. Integration tests
(`Integration/GeziApiFactory`) force mock mode and point SQLite at a temp file, so they never touch the
local `gezi.db`. Unit tests use hand-written fakes (no mocking library).

### Frontend (`frontend/`, Node 20, npm)
```
npm install
npm run dev      # Vite dev server on http://localhost:5173
npm run build    # tsc -b && vite build
npm run lint     # eslint .
npx tsc --noEmit -p tsconfig.app.json   # type-check only
```
No frontend test runner is configured yet.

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
- `frontend/src/lib/api.ts` is the single place that talks to the backend: generic `apiGet`/`apiPost`
  wrappers (prefixed via `resolveApiUrl` with `VITE_API_BASE_URL` — empty in `.env.development`, meaning
  "use the proxy"; an absolute URL in `.env.example` for the non-proxied case) plus one typed function per
  endpoint (`getAttractions`, `getRestaurants`, `planTrip`). Add new backend calls here rather than calling
  `fetch` directly from components.
- `frontend/src/vite-env.d.ts` declares the `ImportMetaEnv` shape for `VITE_API_BASE_URL` — extend this
  when adding new `VITE_*` env vars, or TypeScript will reject `import.meta.env.X` access.
- Wizard state lives in `frontend/src/context/` (`TripContext`) rather than being prop-drilled. The Google
  Maps route URL is built on the frontend (`src/lib/googleMaps.ts`) from the stop order the backend returns;
  `DayPlanDto.GoogleMapsUrl` is intentionally left empty by the backend.

### Backend layers (`Controllers → Services → ExternalClients → Repositories`)

`backend/` follows strict one-way dependency: `Controllers/` → `Services/` (`IAttractionService`,
`IRestaurantService`, `ITripPlannerService`) → `ExternalClients/IPlacesProvider` → (cache only)
`Repositories/IPlaceRepository` → `Data/AppDbContext` (EF Core + SQLite). Each layer depends on the next
layer's interface, never its concrete type. `Dtos/` (`AttractionDto`, `RestaurantDto`, `DayPlanDto`,
`TripInput`, `TripPlanRequestDto`) are the shapes shared across layers and returned directly by
controllers — there is no separate "raw Google" model exposed outside `ExternalClients/GooglePlaces/`.
`Services/RecommendationLimits.MaxResults` caps how many places a service returns, regardless of provider.

**City keys:** every city-keyed lookup (mock data, DB cache) goes through
`ExternalClients/CityKeyNormalizer.Normalize`, which manually folds `İ`/`I`/`ı` to `i` before
`ToLowerInvariant()` — plain `StringComparer.OrdinalIgnoreCase` does **not** match `"istanbul"` against
`"İstanbul"` because that fold is a Turkish-culture rule, not an ordinal one (this once silently returned
zero results). Use it in any new city-keyed lookup.

**`IPlacesProvider` has two interchangeable implementations** (`ExternalClients/`), swapped by a single
`Program.cs` branch reading `PlacesProvider:UseMock` — no code change needed to switch. In both cases the
concrete provider is registered under its own type and exposed as `IPlacesProvider` only through the
`Caching/CachingPlacesProvider` decorator:
- `Mock/MockPlacesProvider.cs` (default) — hand-written realistic data for exactly three cities (`Roma`,
  `Barselona`, `İstanbul`); any other city returns an empty list (200 OK), matching how the real API
  behaves for a no-results query rather than erroring.
- `GooglePlaces/GooglePlacesProvider.cs` — real integration, registered only when `UseMock` is `false`.
  Calls the **Places API (New)** `places:searchText` endpoint (POST, not the legacy Places API). Note the
  relative request URI is `"./places:searchText"`, not `"places:searchText"` — the latter gets misparsed by
  `System.Uri` as a `places://` scheme instead of a path relative to `HttpClient.BaseAddress` (a known .NET
  gotcha whenever a relative path's first segment contains `:`). `ExternalClients/GooglePlaces/Models/`
  holds the internal records matching Google's JSON response; the provider maps them to `Dtos/` records,
  including deriving `Neighborhood` from `addressComponents` (`neighborhood`/`sublocality` types),
  `OpenInfo` from `currentOpeningHours`, and `PhotoUrl` from `photos`. Its `GooglePlacesOptions`/`HttpClient`
  DI wiring is shared with the photo provider and checks for a missing key lazily in the `AddHttpClient`
  factory delegate, not at startup, so a missing key never prevents the app from booting.
- `CachingPlacesProvider` stores results in the SQLite `Place` table (full DTO serialized in
  `PayloadJson`) keyed by normalized city + `PlaceType`, and serves later lookups from there. The cache
  never expires; empty results are deliberately **not** cached, so unknown cities are re-queried each time.
  To force a refetch, delete the city's rows (or `gezi.db`).
- Google error responses (bad key, quota, etc.) become `GooglePlacesApiException`, which
  `Middleware/GooglePlacesExceptionHandler.cs` (`IExceptionHandler`) turns into a `502` `ProblemDetails`
  response — controllers/services never catch Google-specific errors themselves.

**Photos:** `PhotosController` (`GET /api/photos?name=&maxWidthPx=`) depends on `IPlacePhotoProvider`, kept
separate from `IPlacesProvider` because fetching photo bytes is a distinct, key-requiring Google call.
`GooglePlacesPhotoProvider` is the real implementation; in mock mode `NullPlacePhotoProvider` is registered
(mock DTOs have no `PhotoUrl`, so the endpoint is never actually hit).

**Trip planning** (`TripPlannerService`, `POST /api/trips/plan`): re-fetches the city's places through the
services, filters to the selected IDs, then composes three single-purpose strategies from
`Services/Clustering/`:
1. `IDayClusterer` (`KMeansDayClusterer`) — deterministic k-means over lat/lng (planar distance, a
   deliberate simplification at city scale); clusters are assigned to days west→east.
2. `IDayBalancer` (`NearestItemDayBalancer`) — evens out attraction counts across days, then (after
   restaurants are assigned to the day whose attraction centroid is nearest) guarantees at least one
   restaurant per day when enough are selected.
3. `IRouteOrderer` (`NearestNeighborRouteOrderer`) — orders each day's stops with nearest-neighbor + 2-opt
   to avoid zigzag routes. Uses true (square-rooted) distance in 2-opt, since summed squared distances
   don't preserve ordering.
