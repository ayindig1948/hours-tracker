# Hours Tracker

A small office time tracker. Each person logs their own hours against a client and project, marks them billable or not, and the reports show hours and dollars by person, client, project or day, with a CSV export and an "invoiced" flag.

- **Front end:** React 19 + TypeScript, built with Vite (`web/`)
- **API:** ASP.NET Core 8 minimal API in C# (`api/HoursTracker.Api/`)
- **Database:** SQLite through EF Core 8, with migrations
- **Tests:** xUnit integration tests that run the real API against a temp SQLite file (`tests/`)

## What it does

| Area | Details |
| --- | --- |
| People | Name, email, default hourly rate, active/inactive |
| Clients & projects | Each project belongs to a client. A project can have its own rate and can default to billable or non-billable (e.g. "Internal / Admin") |
| Timesheet | Pick a person, log date, project, hours (decimals, 1.25 = 1h15m), description, billable. Week view with day and week totals. A start/stop timer fills in the hours for you |
| Billing rates | Each entry's rate is picked when it's saved: the rate typed on the entry, else the project's rate, else the person's rate. The rate is stored on the entry, so changing a rate later doesn't rewrite past bills |
| Reports & billing | Filter by dates, person, client, project, billable / not invoiced. Group by person, client, project or day. Download CSV. Tick entries and mark them invoiced; invoiced entries are locked from edits until un-marked |

Time is stored as whole minutes and money as whole cents, so totals are always exact.

There is **no login yet**: anyone who can open the site can enter hours for anyone. That's fine on your own machine or office network. Before putting it on the internet, put it behind a sign-in (see [docs/cloudflare.md](docs/cloudflare.md), Cloudflare Access is the quickest).

## Run it locally

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download) and [Node.js 20+](https://nodejs.org/).

```bash
# 1. API (http://localhost:5080). Creates hours-tracker.db and adds sample data in Development.
cd api/HoursTracker.Api
dotnet run

# 2. Front end (http://localhost:5173), in a second terminal. Calls to /api are proxied to the API.
cd web
npm install
npm run dev
```

Open http://localhost:5173. The sample data (two people, a sample client, a few entries) is only added when the database is empty and `SeedSampleData` is true, which it is in `appsettings.Development.json`. Delete `hours-tracker.db` to start fresh.

Run the tests from the repo root:

```bash
dotnet test
```

### Visual Studio / Rider

Open `HoursTracker.sln`, run the `HoursTracker.Api` project (profile `http`), and run `npm run dev` in `web/`.

## Database and migrations

The API applies EF Core migrations on start-up, so the SQLite file is created or upgraded automatically. To change the schema:

```bash
dotnet tool restore                      # installs dotnet-ef from .config/dotnet-tools.json
cd api/HoursTracker.Api
dotnet ef migrations add AddSomething -o Data/Migrations
```

Then run `scripts/make-d1-schema.sh` to refresh `db/schema.sql` (plain SQLite) and `db/d1-schema.sql` (the same SQL in the form Cloudflare D1 accepts).

The connection string is `ConnectionStrings:HoursTracker` in `appsettings.json` (or the env var `ConnectionStrings__HoursTracker`).

## Deploying

Three ways, from simplest:

1. **One app (API serves the site).** `scripts/publish.sh` builds the React app into the API's `wwwroot` and publishes to `./publish`. Run `dotnet HoursTracker.Api.dll` anywhere .NET 8 runs (Windows server, IIS, Azure App Service, a Linux box).
2. **One container.** `docker build -t hours-tracker .` then `docker run -p 8080:8080 -v hours-data:/data hours-tracker`. The database lives on the `/data` volume.
3. **Cloudflare.** See [docs/cloudflare.md](docs/cloudflare.md) for the options: React on Cloudflare Pages with the C# API elsewhere, the container on Cloudflare Containers, or moving the API to a Worker with D1.

If the site and the API are on different addresses, build the site with `VITE_API_URL=https://your-api-address` (see `web/.env.example`) and add the site's address to `Cors:AllowedOrigins` in the API settings.

## API

All JSON. Hours and rates are decimals; dates are `yyyy-MM-dd`.

| Method | Path | Notes |
| --- | --- | --- |
| GET/POST | `/api/people` | `?includeInactive=true` |
| PUT/DELETE | `/api/people/{id}` | Delete is refused if the person has hours; mark inactive instead |
| GET/POST | `/api/clients` | |
| PUT/DELETE | `/api/clients/{id}` | |
| GET/POST | `/api/projects` | `?clientId=` |
| PUT/DELETE | `/api/projects/{id}` | |
| GET/POST | `/api/entries` | Filters: `personId, clientId, projectId, from, to, billable, invoiced` |
| PUT/DELETE | `/api/entries/{id}` | Refused (409) while the entry is invoiced |
| POST | `/api/entries/mark-invoiced` | `{ "ids": [1,2], "invoiced": true }` |
| GET | `/api/reports/summary` | Same filters plus `groupBy=person\|client\|project\|day` |
| GET | `/api/reports/entries.csv` | Same filters |
| GET | `/api/health` | |

Example entry:

```json
POST /api/entries
{ "personId": 1, "projectId": 2, "date": "2026-12-24", "hours": 1.5, "description": "Order screen", "isBillable": true }
```

Leave out `rate` to use the project or person rate, and leave out `isBillable` to use the project's default.

## Project layout

```
api/HoursTracker.Api/      C# API
  Data/                    Entities, DbContext, migrations, sample data
  Endpoints/               People, clients/projects, entries, reports
tests/HoursTracker.Tests/  Integration tests
web/                       React + Vite front end
  src/pages/               Timesheet, Reports, People, Clients
db/                        Generated SQL schema (SQLite and D1)
scripts/                   publish.sh, make-d1-schema.sh
docs/cloudflare.md         Path to Cloudflare
```

## Ideas for later

- Sign-in, so each person only sees and edits their own hours (and an admin role for billing)
- Invoices as their own table (number, client, date, PDF) instead of only an "invoiced" flag
- Weekly approval / lock of timesheets
- Expenses alongside hours
