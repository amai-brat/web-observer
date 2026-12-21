**English** | [Русский](README.ru.md)

# WebObserver

A service that checks web resources on a schedule and emails you when something
changes. The whole check history is stored, and every change can be opened and
inspected.

![My tracked resources](docs/images/en/home.png)

## Features

- Three tracking templates:
  - **file** — content changes by SHA-256, copies of every version in S3
    storage;
  - **YouTube playlist** — added, removed and unavailable videos, saved video
    details, Web Archive search;
  - **HTML element** — the value of a page element by XPath, such as a product
    price or an exchange rate.
- Cron schedule: every day, week or month.
- Observation history, snapshots and a diff with the previous check.
- Email notifications triggered by the template.
- Russian and English UI, light and dark theme.

## Stack

- **frontend** — React, TypeScript, Vite, Tailwind CSS.
- **core-api** — ASP.NET Core, EF Core, PostgreSQL.
- **collector** — Go.
- **PostgreSQL** — master and two read-only replicas.
- **RustFS** — S3-compatible storage.
- **RabbitMQ** — notification events from `collector` to `core-api`.
- **Mailpit** — local SMTP server for checking emails.
- **Caddy** — entry point and HTTPS.

## Quick start

```sh
docker compose -f deploy/compose.yaml up --build
```

The site is at <https://localhost/>, emails show up in Mailpit at
<http://localhost:8025>. Before the first run read
[docs/deployment.md](docs/deployment.md): it covers the RustFS bucket, settings
and the addresses of the other services.

## Documentation

- [User guide](docs/user-guide.md)
- [Architecture](docs/architecture.md)
- [Running](docs/deployment.md)
- Services: [core-api](src/core-api/README.md),
  [collector](src/collector/README.md),
  [frontend](src/frontend/README.md),
  [load-test](load-test/README.md)

## License

[AGPL-3.0](LICENSE)
