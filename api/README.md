# woTracker API

ASP.NET Core (.NET 10) + PostgreSQL 18.

## Run locally

Requirements: .NET 10 SDK and Postgres 18 running on `localhost:5432` (user `postgres`, database
`postgres`; see `src/Api/appsettings.Development.json`).

```powershell
dotnet run --project src/Api     # API on https://localhost:7258 (the web app calls this one)
```

Check it: <https://localhost:7258/health>

On start the API applies any pending EF Core migrations. Tests (`dotnet test`) use the same local
database, so Postgres must be running.

### Database changes

The schema lives in `src/Api/Data/AppDbContext.cs` and the entity classes. After changing them, add
a migration (`dotnet-ef` is a local tool, so `dotnet tool restore` once):

```powershell
dotnet ef migrations add <Name> --project src/Api --output-dir Data/Migrations -- --environment Development
```

## Code layout

| Folder | Holds |
|---|---|
| `Auth/` | Sign-in: endpoints (HTTP only), `LoginCodeService` and `SessionService` (the logic), entities, the code email's text, CSRF check, `AuthOptions` |
| `Email/` | Sending only: `IEmailSender.SendAsync(to, subject, text)`, Resend or the console in Development, `EmailOptions` |
| `Data/` | `AppDbContext`, `DatabaseOptions`, migrations |
| `Health/` | `/health` |
| `Hosting/` | Running behind Cloudflare and Traefik |
| `Resources/` | User-facing text, one `.resx` per language, in a folder per feature (`Auth/LoginCodeEmail.resx` English, `.lt.resx` Lithuanian) |

Each folder has a `…Setup` class (`AddDatabase`, `AddSessionAuth`, `UseSessionAuth`, …), so `Program.cs` only lists the parts. Settings are typed `…Options` classes, checked at startup.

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
| Database host and password | `appsettings.Development.json` | Coolify env vars | Coolify env vars | Coolify env vars |
| OpenAPI (`/openapi/v1.json`) | on | on | on | off |
| Error details in `/health` | yes | yes | yes | no |

Load order, later overrides earlier: `appsettings.json` → `appsettings.{Env}.json` → user-secrets
(local only) → environment variables. An env var maps to a key by replacing `:` with `__`
(`Database__Host` → `Database:Host`). Names are case-insensitive.

| Key | Default (`appsettings.json`) | Env var on Coolify |
|---|---|---|
| `Database:Host` | — | `Database__Host` **required** |
| `Database:Password` | — | `Database__Password` **required, secret** |
| `Database:Port` | `5432` | `Database__Port` (optional) |
| `Database:Name` | `wotracker` | `Database__Name` (optional) |
| `Database:Username` | `wotracker` | `Database__Username` (optional) |
| `Cors:AllowedOrigins` | — | `Cors__AllowedOrigins__0` **required**: the web app's origin (locally `https://localhost:5173` and `:4173`, in `appsettings.Development.json`) (`__1`, `__2`… for more) |
| `Email:ApiKey` | — | `Email__ApiKey` **required, secret** (Resend API key) |
| `Email:From` | — | `Email__From` **required** (`woTracker <login@your-domain>`) |
| `Email:ReplyTo` | — | `Email__ReplyTo` (optional) |
| `Auth:GoogleClientId` | — | `Auth__GoogleClientId` (optional; Google sign-in is off without it) |

Locally, leave `Email:ApiKey` empty: sign-in codes are written to the API's console instead of sent.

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
Email__ApiKey=RESEND_API_KEY
Cors__AllowedOrigins__0=https://wotracker.example.com
Email__From=woTracker <login@dev.example.com>
```

Mark `Database__Password` and `Email__ApiKey` as secret. Staging and Production use the same keys with their own values.

The API has its own subdomain (`wotracker-api.example.com`, routes at the root such as `/auth/me`) next to the web app
(`wotracker.example.com`). Both must be subdomains of the same domain: the session cookie is
`SameSite=Strict`, so browsers only send it between the same site. The web app gets the API's address
from the build variable `VITE_API_URL`; the API allows the web app's origin through
`Cors__AllowedOrigins__0`. Rate limits use the
client IP from Cloudflare's `CF-Connecting-IP` header, so the server must only accept traffic that
comes through Cloudflare (firewall or Cloudflare Tunnel); otherwise anyone can fake that header.
At most 100 sign-in emails go out a day (Resend's free plan); raise `LoginCodeSendLimits.EmailsPerDay`
on a paid plan.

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
