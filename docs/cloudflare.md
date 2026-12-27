# Path to Cloudflare

The front end is a plain static site, so it fits Cloudflare Pages as-is. The C# API is the part that needs a choice, because Cloudflare Workers run JavaScript/TypeScript (and WebAssembly), not a normal ASP.NET Core server, and a SQLite *file* needs a disk that stays put.

Here are the options, from least change to most.

## Option A: Site on Cloudflare Pages, C# API hosted elsewhere (recommended first step)

Keep the API exactly as it is and run it anywhere .NET runs: Azure App Service, a small VPS, Fly.io, Render, or a machine in the office.

1. **Deploy the site to Pages.** In the Cloudflare dashboard: Workers & Pages → Create → Pages → connect this GitHub repo.
   - Root directory: `web`
   - Build command: `npm run build`
   - Output directory: `dist`
   - Environment variable: `VITE_API_URL=https://api.yourdomain.com`
2. **Run the API** (`scripts/publish.sh`, or the Dockerfile) with the SQLite file on a disk or volume that persists.
3. **Allow the site in CORS.** Set `Cors__AllowedOrigins__0=https://hours.yourdomain.com` (or the `*.pages.dev` address) on the API.
4. **Point a hostname at the API.** Either a normal DNS record proxied by Cloudflare, or, if the API runs on an office machine with no public address, a **Cloudflare Tunnel** (`cloudflared tunnel`), which needs no open ports.
5. **Add sign-in.** Put both hostnames behind **Cloudflare Access** (Zero Trust → Access → Applications). People sign in with email codes or Google/Microsoft before they can reach the app. This covers the "no login yet" gap without code changes.

Nothing in the code has to change for this option.

## Option B: The whole app as a container on Cloudflare Containers

Cloudflare Containers (generally available since April 2026) runs a Docker image, started and routed by a Worker. The repo's `Dockerfile` already builds the API with the React site inside it.

The catch is storage: a container's disk is temporary and is wiped when the container stops or is replaced, so the SQLite file would not survive. To use this option you would either:

- move the data to **D1** and call it from the C# API over Cloudflare's D1 HTTP API (more work, and every query becomes a network call), or
- keep SQLite but copy the database to **R2** on a schedule and restore it on start-up (fine for a small office, but a crash can lose recent entries).

Because of that, Option A or C is usually the better fit. Option B is worth it if you want everything on Cloudflare and are happy to change the data layer.

Docs: https://developers.cloudflare.com/containers/

## Option C: API as a Cloudflare Worker with D1 (fully on Cloudflare)

D1 is Cloudflare's managed database, and it is SQLite underneath, so the schema moves over unchanged. The API itself would be rewritten in TypeScript as a Worker (small: about ten routes).

What carries over:
- `db/d1-schema.sql` is generated from the EF Core migrations and is ready for D1:
  ```bash
  npx wrangler d1 create hours-tracker
  npx wrangler d1 execute hours-tracker --remote --file=db/d1-schema.sql
  ```
- The tables store minutes and cents as integers and dates as `yyyy-MM-dd` text, so the same queries work in D1.
- The React app doesn't change: it only needs `VITE_API_URL`, or the Worker can serve the site from the same address with static assets.
- The routes and JSON shapes in the README are the contract the Worker needs to match. The C# integration tests describe the rules (rate fallback, invoiced entries locked, validation).

What changes:
- The C# code is replaced by a Worker (Hono is a light router that works well on Workers).
- Future schema changes: keep using EF migrations as the source of truth and re-run `scripts/make-d1-schema.sh`, or switch to `wrangler d1 migrations`.

## Which to pick

| | Code changes | Data safety | Cost for a small office |
| --- | --- | --- | --- |
| A. Pages + API elsewhere | None | Good (SQLite on a real disk; back it up) | Pages free; API host from about $5/month, or free on an office PC with a Tunnel |
| B. Cloudflare Containers | Data layer changes | Needs D1 or R2 backups | Paid Workers plan plus container usage |
| C. Worker + D1 | Rewrite the API in TypeScript | Good (D1 is managed and backed up) | Usually inside the free/paid Workers allowances |

A reasonable route: start with **A** (deploy today, add Cloudflare Access for sign-in), and move to **C** later if you want to drop the separate API host.
