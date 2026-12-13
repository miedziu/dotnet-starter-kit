# 1Polska — Civic Portal

Public-facing civic platform built on the FullStackHero starter kit. Visitors can browse the 41 electoral districts and candidate profiles without an account; signing in unlocks voting and the account area.

Built with React 19, Vite 8, TypeScript 6, TanStack Query, React Router, Tailwind 4 + shadcn/ui, and Recharts. Standalone — not part of a pnpm workspace.

## Prerequisites

- Node.js 20+
- The API running (locally or remote)

## Install & run

### Option A — run everything through Aspire (recommended)

The AppHost launches Postgres, Redis, RustFS, the API, and this portal together, with
`VITE_API_BASE_URL` wired via service discovery.

```bash
npm install --prefix clients/portal   # one-time
dotnet run --project src/Host/FSH.Starter.AppHost
```

Aspire exposes this portal on <http://localhost:5175>.

### Option B — run the frontend standalone

Useful when the API is already running elsewhere.

```bash
cd clients/portal
npm install
npm run dev          # http://localhost:5175
```

Point it at the API with `VITE_API_BASE_URL` (defaults to `https://localhost:7030`). Runtime settings
ship in `public/config.json` — production reads `/config.json`, not build-time `VITE_*` variables.

## Scripts

| Script            | What it does                          |
| ----------------- | ------------------------------------- |
| `npm run dev`     | Vite dev server on port 5175          |
| `npm run build`   | `tsc -b` + `vite build` → `dist/`     |
| `npm run preview` | Preview the production build          |
| `npm run lint`    | ESLint (flat config)                  |
| `npm run test:e2e`| Playwright (route-mocked, no backend) |

## Layout

| Variable              | Default                  | Purpose                                       |
|-----------------------|--------------------------|-----------------------------------------------|
| `VITE_API_BASE_URL`   | `http://localhost:5030`  | API origin used by the dev proxy              |
| `VITE_DEFAULT_TENANT` | `root`                   | Default tenant header for unauthenticated calls |

## Architecture

```
src/
├── api/          		# Typed hand-written API clients (civic, identity, files, sessions)
├── auth/         		# JWT-backed auth, token store, route guard
├── components/   		# layout shell, UI primitives, list helpers
│   ├── layout/   		# Sidebar, Topbar, AppShell
│   └── ui/       		# shadcn primitives
├── locales/      		# pl-PL catalogs (Polish-only)
├── pages/        		# public browse pages + signed-in account/settings
├── routes.tsx    		# public shell + protected /app shell
├── sse/
│   ├── sse-api.ts      # POST /api/v1/sse/token
│   └── sse-context.tsx # SSE connection manager (fetch-based streaming)
├── styles/globals.css  # Tailwind 4 CSS-first + shadcn variables
├── i18n.ts       		# eager shell catalogs + lazy route catalogs
└── App.tsx, main.tsx, routes.tsx
```

## Notes

- Sessions are stored under `fsh.portal.*` so this app can run alongside the vendored dashboard.
- The tenant is fixed to the single platform tenant (`root`); the login form does not ask for one.
- Public GETs call `apiFetch(..., { skipAuth: true })`; anything that mutates requires a session.
