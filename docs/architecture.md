**English** | [Русский](architecture.ru.md)

# Architecture

## Services

```mermaid
flowchart LR
    browser[Browser] --> caddy[Caddy]
    caddy -->|/| front[frontend<br/>static files]
    caddy -->|/api/*| api[core-api]
    caddy -->|/web-observer/*| s3[(RustFS / S3)]
    api -->|writes| pg0[(postgres0<br/>master)]
    api -->|reads| pg12[(postgres1, postgres2<br/>replicas)]
    pg0 -. streaming replication .-> pg12
    api --> s3
    collector[collector] --> pg0
    collector --> s3
    collector --> sites[Websites, YouTube API]
    collector -->|events| mq[RabbitMQ]
    mq --> api
    api -->|SMTP| mail[Mailpit / SMTP]
```

| Service | What it does |
|---|---|
| `frontend` | React + TypeScript + Vite. Built into static files served by Caddy |
| `core-api` | ASP.NET Core + EF Core. API for the frontend, database migrations, sending emails |
| `collector` | Go service. Checks resources on schedule and stores the results |
| PostgreSQL | Master `postgres0` and two read-only replicas `postgres1`, `postgres2` |
| RustFS | S3-compatible storage for saved files |
| RabbitMQ | Queue of notification events from `collector` to `core-api` |
| Mailpit | Local SMTP server with a web UI for viewing emails |
| Caddy | The only public entry point, handles HTTPS |

## How a resource is checked

1. A user adds a resource. `core-api` stores it in `tracked_resources` and
   computes the next check time `next_run_at` from the cron expression.
2. Every couple of seconds `collector` picks up resources that are due. It
   claims them in a short transaction with `SELECT ... FOR UPDATE SKIP LOCKED`:
   the resource gets a lease (`lock_id`, `locked_until`) and the transaction is
   committed right away. That way several collector instances never take the
   same resource, and network requests don't keep a transaction open.
3. A worker downloads the file, playlist or page. The number of concurrent
   requests per host is limited so that we don't overload other people's sites.
4. The result is saved in a second short transaction: the observation
   (`observations`), the snapshot and, if something changed, the diff (`diffs`).
   File content goes to RustFS when storage is enabled. Then `next_run_at` is
   recalculated.
5. If the check fails, the collector postpones the next attempt with
   exponential backoff.
6. After a successful save the collector evaluates the template trigger and,
   if it fires, publishes an event to RabbitMQ.

See the [collector README](../src/collector/README.md) for details.

## Templates

A template defines what exactly is tracked. All resources live in one table,
`tracked_resources`, and differ by the `discriminator` column (TPH inheritance
in EF Core). Each template has its own snapshot tables.

| Template | `discriminator` | What is stored | Email trigger |
|---|---|---|---|
| File | `file` | SHA-256, size, ETag, optionally the file in S3 — `file_snapshots` | `file_sha256_changed`: SHA-256 changed |
| YouTube playlist | `youtube_playlist` | list of videos and their state — `playlist_snapshots`, `playlist_snapshot_videos`, `video_states` | `youtube_video_unavailable`: a video became unavailable |
| HTML element | `html_element` | `textContent`, `innerHTML`, `outerHTML` of the first element matched by XPath — `html_element_snapshots` | `html_element_value_changed`: text changed, element appeared or disappeared |

`GET /api/v1/templates` returns the templates together with their triggers.

## Database and replicas

`core-api` writes to the master (`ConnectionStrings:WriteDb`) and reads from the
replicas (`ConnectionStrings:ReadDb` with `Target Session Attributes=prefer-standby`
and `Load Balance Hosts=true`). If the replicas are down, reads go to the
master. `collector` only talks to the master.

The replicas get changes through asynchronous streaming replication (WAL). The
master creates the replication user in
[`deploy/init-primary.sh`](../deploy/init-primary.sh), and on first start the
replicas clone the master with `pg_basebackup` in
[`deploy/init-standby.sh`](../deploy/init-standby.sh). Since replication is
asynchronous, freshly written data may reach a replica with a small delay.

EF Core migrations live in `core-api` and are applied when it starts.

## Notifications

```mermaid
sequenceDiagram
    participant C as collector
    participant Q as RabbitMQ
    participant A as core-api
    participant S as SMTP (Mailpit)
    C->>C: save observation, evaluate trigger
    C->>Q: event (exchange web-observer.notifications, key email)
    Q->>A: queue web-observer.notifications.email
    A->>S: email via MailKit
    A->>Q: ack
```

- The queue is durable, `collector` publishes with publisher confirms.
- `core-api` acks a message only after the email is sent. If SMTP is down, the
  message is published again with a 5 second delay, up to 5 retries.
- The email goes to the resource owner. The subject is
  `[WebObserver] <template>: <trigger>`.

## Security

- JWT authentication, a token is valid for 60 minutes. Passwords are stored as
  salted PBKDF2 hashes.
- Users only see their own resources.
- The collector refuses private and special addresses (localhost, local
  networks, cloud metadata endpoints), so it can't be used to reach internal
  services (SSRF protection).
- Links to files in S3 are presigned URLs with a limited lifetime.
