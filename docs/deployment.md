**English** | [Русский](deployment.ru.md)

# Running

## Requirements

- Docker with Compose v2 (`docker compose`).
- To work on a single service: .NET SDK 11 (`core-api`), Go 1.26
  (`collector`), Node.js 24 and pnpm (`frontend`).

## Running everything

```sh
docker compose -f deploy/compose.yaml up --build
```

This starts PostgreSQL (master and two replicas), RustFS, RabbitMQ, Mailpit,
`core-api`, `collector` and Caddy with the built frontend. `core-api` applies
the database migrations on startup.

On the first run, create the bucket in RustFS, the collector doesn't create it.
Open the console at <http://localhost:9001>, log in with `rustfsadmin` /
`rustfsadmin` and create a bucket named `web-observer`.

On Windows the `deploy/init-*.sh` scripts must have LF line endings. If git
converted them to CRLF (`core.autocrlf=true`), the replicas won't start. Run
`git config --global core.autocrlf input` before cloning, or switch the line
endings in your editor.

## Addresses

| Address | What's there |
|---|---|
| `https://localhost/` | the website |
| `https://localhost/api/*` | `core-api` |
| `https://localhost/web-observer/*` | RustFS S3 API (through Caddy) |
| `http://localhost:9001` | RustFS console |
| `http://localhost:8025` | Mailpit: every email the app sends |
| `http://localhost:15672` | RabbitMQ management UI (`webobserver` / `webobserver`) |
| `localhost:5440` | PostgreSQL master |
| `localhost:5441`, `localhost:5442` | PostgreSQL replicas |

For `localhost` Caddy issues a certificate from its internal CA, so the browser
asks you to accept it once. For a real domain set `APP_HOST` and Caddy will get
a Let's Encrypt certificate.

`core-api` talks to RustFS at the internal address `http://rustfs:9000`, but
puts the public `https://${APP_HOST}` into download links. Caddy keeps the
`/{bucket}/{key}` path as is, so the link signature stays valid.

## Settings

The defaults work for a local run. To change them, create a `.env` file next to
`deploy/compose.yaml`.

| Variable | Default | Purpose |
|---|---|---|
| `APP_HOST` | `localhost` | site domain |
| `CADDY_HTTP_PORT`, `CADDY_HTTPS_PORT` | `80`, `443` | Caddy ports |
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB` | `appuser`, `app_password`, `appuser` | database |
| `REPLICATION_USER`, `REPLICATION_PASSWORD` | `replicator`, `replpassword` | replication user |
| `JWT_SECRET_KEY` | development key | JWT signing key, must be changed in production |
| `RUSTFS_ACCESS_KEY`, `RUSTFS_SECRET_KEY` | `rustfsadmin` | RustFS credentials |
| `RUSTFS_CONSOLE_PORT` | `9001` | RustFS console port |
| `S3_BUCKET`, `S3_REGION` | `web-observer`, `us-east-1` | S3 bucket and region |
| `YOUTUBE_API_KEY` | — | YouTube Data API v3 key, playlists are not checked without it |
| `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | `webobserver` | RabbitMQ credentials |
| `RABBITMQ_AMQP_PORT`, `RABBITMQ_MANAGEMENT_PORT` | `5672`, `15672` | RabbitMQ ports |
| `MAILPIT_SMTP_PORT`, `MAILPIT_HTTP_PORT` | `1025`, `8025` | Mailpit ports |
| `SMTP_FROM_ADDRESS`, `SMTP_FROM_NAME` | `noreply@web-observer.local`, `WebObserver` | email sender |
| `COLLECTOR_LOG_LEVEL` | `info` | collector log level |

In compose, `core-api` always sends emails to Mailpit. For real email, change
`SmtpOptions__Host` and `SmtpOptions__Port` of `core-api` in
`deploy/compose.yaml` and add `SmtpOptions__UserName`, `SmtpOptions__Password`,
and `SmtpOptions__UseSsl` or `SmtpOptions__UseStartTls`.

The rest of the collector settings are described in its
[README](../src/collector/README.md#environment-variables).

## Running a single service

You can run only the infrastructure in Docker and start the service you work on
locally:

```sh
docker compose -f deploy/compose.yaml up -d postgres0 postgres1 postgres2 rustfs rabbitmq mailpit
```

How to run each service:

- [core-api](../src/core-api/README.md)
- [collector](../src/collector/README.md)
- [frontend](../src/frontend/README.md)

## Load testing

The separate stand and scenarios are described in [load-test](../load-test/README.md).
