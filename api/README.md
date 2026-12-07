# woTracker API

ASP.NET Core (.NET 10) + PostgreSQL 18.

## Run locally

Requirements: .NET 10 SDK and Postgres 18 running on `localhost:5432` (user `postgres`, database
`postgres`; see `src/Api/appsettings.Development.json`).

```powershell
dotnet run --project src/Api --launch-profile http     # API on http://localhost:5252
```

Check it: <http://localhost:5252/health>

### Local HTTPS (API and web)

The default launch profile is `https` (`https://localhost:7258`, plus `http://localhost:5252`). The
web app's Vite server reuses the same .NET development certificate. One-time setup per machine:

```powershell
dotnet dev-certs https --trust
dotnet dev-certs https --export-path "$env:USERPROFILE\.aspnet\https\localhost.pem" --format Pem --no-password
```

`npm run dev` then serves `https://localhost:5173`. Without the exported files it falls back to
HTTP. The exported `localhost.key` is a private key: keep it outside the repo.

Local settings live in `src/Api/appsettings.Development.json`. If your Postgres differs (other
port, user or password), override single keys with user-secrets instead of changing that file:

```powershell
dotnet user-secrets init --project src/Api        # once
dotnet user-secrets set "Database:Port" "5433" --project src/Api
dotnet user-secrets set "Database:Password" "..." --project src/Api
```

## Configuration

Locally everything comes from `appsettings.Development.json`. On Coolify, everything
environment-specific comes from env vars on the API app; the committed files only hold shared
defaults (`appsettings.json`) and Production log levels (`appsettings.Production.json`).

| | Local | Dev | Staging | Production |
|---|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` (launch profile) | `Dev` | `Staging` | `Production` |
| Database host, password, CORS origin | `appsettings.Development.json` | Coolify env vars | Coolify env vars | Coolify env vars |
| OpenAPI (`/openapi/v1.json`) | on | on | on | off |
| Error details in `/health` | yes | yes | yes | no |

Load order, later overrides earlier: `appsettings.json` → `appsettings.{Env}.json` → user-secrets
(local only) → environment variables. An env var maps to a key by replacing `:` with `__`
(`Database__Host` → `Database:Host`). Names are case-insensitive.

| Key | Default (`appsettings.json`) | Env var on Coolify |
|---|---|---|
| `Database:Host` | — | `Database__Host` **required** |
| `Database:Password` | — | `Database__Password` **required, secret** |
| `Cors:AllowedOrigins` | — | `Cors__AllowedOrigins__0` **required** (`__1`, `__2`… for more) |
| `Database:Port` | `5432` | `Database__Port` (optional) |
| `Database:Name` | `wotracker` | `Database__Name` (optional) |
| `Database:Username` | `wotracker` | `Database__Username` (optional) |

The app refuses to start when a required value is empty, and the error names the missing env var.

### Coolify app settings

| Setting | Value |
|---|---|
| Build Pack | Dockerfile |
| Base Directory | `/api` |
| Ports Exposes | `8080` |
| Healthcheck | enabled, path `/health`, port `8080` |
| Include Source Commit in Build | on (fills the `version` field in `/health`) |

### Coolify PostgreSQL resource (one per environment)

PostgreSQL 18, created in the same Coolify environment as the API app. When creating it, set
**Username** `wotracker` and **Initial Database** `wotracker` so they match `appsettings.json`.
Keep the public port off. Its internal URL has the values you need:

```
postgres://wotracker:PASSWORD@HOST:5432/wotracker
```

### Coolify environment variables (per app, runtime, not build variables)

Paste into the env var editor's Developer view, without quotes:

```env
ASPNETCORE_ENVIRONMENT=Dev
Database__Host=HOST
Database__Password=PASSWORD
Cors__AllowedOrigins__0=https://dev.example.com
```

Mark `Database__Password` as secret. Staging and Production use the same keys with their own values.

## Health check

`GET /health` checks the API and the database connection.

- `200` with `"status": "Healthy"` when everything works
- `503` with `"status": "Unhealthy"` otherwise. The body still says which check failed. Outside
  Production it also includes the error, e.g. `28P01: password authentication failed`.

```json
{
  "status": "Healthy",
  "environment": "Dev",
  "version": "1.0.0+a8722c0...",
  "timestamp": "2026-12-05T11:36:52Z",
  "durationMs": 12,
  "checks": { "database": { "status": "Healthy", "durationMs": 9, "error": null } }
}
```

Use the same path as the Coolify container healthcheck.
