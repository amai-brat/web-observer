**English** | [Русский](README.ru.md)

# WebObserver Frontend

The WebObserver UI: React 19, TypeScript, Vite, Tailwind CSS. Server data is
loaded with TanStack Query and axios, client state (auth, language, theme) is
kept in zustand, translations use i18next.

## Structure

The code in `src` is split into layers:

| Folder | Contents |
|---|---|
| `app` | router, providers (react-query, theme), shared layout |
| `pages` | pages: `main`, `signin`, `signup`, `home` (resource list), `tracked-resource` (resource page) |
| `widgets` | site header |
| `features` | sign in and sign up: requests and token store |
| `entities` | requests and types for resources, observations and templates |
| `shared` | axios client, settings, translations (`shared/i18n/index.ts`) |

Routes: `/`, `/signin`, `/signup`, `/home`, `/tracked-resource/:id`.
`/home` and `/tracked-resource/:id` require signing in.

## Running

You need Node.js 24 and pnpm.

```sh
pnpm install
pnpm dev
```

The dev server runs at `http://localhost:5173`. The API address comes from
`VITE_API_BASE_URL`, by default `http://localhost:5170` (`core-api` started
with `dotnet run`).

`core-api` has no CORS setup at the moment, so the browser blocks requests from
`localhost:5173` to another origin. For now it is easier to check the frontend
through the shared compose file, where Caddy serves it from the same origin as
the API:

```sh
docker compose -f deploy/compose.yaml up --build
```

## Commands

| Command | What it does |
|---|---|
| `pnpm dev` | dev server with hot reload |
| `pnpm build` | type check and build into `dist` |
| `pnpm lint` | ESLint |
| `pnpm preview` | preview the production build |

In Docker the frontend is built into the Caddy image, see
[`deploy/Caddy.Dockerfile`](../../deploy/Caddy.Dockerfile). An empty
`VITE_API_BASE_URL` at build time means requests go to the same origin the site
is opened from.
