**English** | [Русский](README.ru.md)

# WebObserver Collector

The observer service, written in Go. It periodically checks tracked resources
(files, YouTube playlists, elements by XPath; new kinds are added as templates)
on their cron schedule, detects changes and stores observations and snapshots
in the PostgreSQL database shared with `core-api` and in S3-compatible storage
(RustFS).

## Architecture

```
 [ PostgreSQL ] ──(claim: short SKIP LOCKED transaction + lease)──▶ [ Claimer ]
       ▲                                                               │
       │  Persist result (Commit)                                      │ chan Task (backpressure)
       ▼                                                               ▼
 [ Persister (2nd short transaction) ] ◀── Result ── [ Worker pool ] ◀── [ Dispatcher: per-host limiter ]
                                          ▲                              │
                                          └──── HTTP / YouTube / S3 ─────┘
```

Key decisions:

- **Lease-based lock + a short `SELECT ... FOR UPDATE SKIP LOCKED`.** A task is
  claimed in one short transaction (a few ms): rows are locked, `lock_id` and
  `locked_until` are set, and the transaction is committed right away. Slow
  network I/O happens **outside** the transaction. If a worker dies, the lease
  expires by `locked_until` and another instance picks the resource up.
- **`next_run_at`** is computed by `core-api` when a resource is created or
  updated, and recalculated by the collector after every observation. The
  partial index `ix_tracked_resources_due` covers only active tasks.
- **Pull-based with backpressure.** The claimer takes exactly as many tasks
  from the DB as there are free workers (at most `claim_batch`), so the queue
  doesn't grow forever and tasks don't go stale in memory.
- **Two-level rate limiting.** Global concurrency is limited by the worker pool
  size, and every host has its own token bucket (`golang.org/x/time/rate`)
  plus a limit on concurrent requests. If the limiter would make a worker wait
  too long, the worker **doesn't block**: it returns the task to the DB with a
  new, shifted `next_run_at`, and other domains keep being processed (no
  head-of-line blocking).
- **Template registry.** Each template (`file`, `youtube_playlist`,
  `html_element`) implements the `observer.Observer` interface and is registered
  by its discriminator.
- **Streaming file processing.** The response body is read through
  `io.TeeReader` + `io.LimitReader` (SHA-256 and length are computed on the fly
  without loading the whole file into memory), and with `save_to_storage`
  enabled it is streamed to S3 via multipart upload.
- **SSRF protection.** A custom `net.Dialer.Control` blocks reserved and
  private ranges (loopback, RFC1918, cloud metadata, etc.).
- **Graceful shutdown.** On SIGINT/SIGTERM the claimer stops taking new tasks,
  the pool waits for the tasks it already has (with a timeout), and a
  background heartbeat goroutine keeps extending the lease.

## Running

Locally (PostgreSQL and RustFS must be running, see `deploy/compose.yaml`):

```sh
go run ./cmd/collector
```

In Docker (through the shared compose file):

```sh
docker compose -f deploy/compose.yaml up --build collector
```

Apply the `core-api` migrations first: the collector expects the
`next_run_at` and `consecutive_failures` columns and a nullable
`file_snapshots.object_key`. The `S3_BUCKET` bucket must already exist, the
collector doesn't create it. For example, for a local RustFS:

```sh
AWS_ACCESS_KEY_ID='rustfsadmin' \
AWS_SECRET_ACCESS_KEY='rustfsadmin' \
aws --region us-east-1 --endpoint-url http://localhost:9000 s3 mb s3://web-observer
```

With several collector instances the per-host limits are counted locally, so
the actual load on a host is multiplied by the number of instances. Start with
one or two instances or lower `COLLECTOR_PER_HOST_RPS`.

## Environment variables

All settings come from environment variables (see `internal/config`):

| Variable | Default | Description |
|---|---|---|
| `COLLECTOR_DATABASE_URL` | `postgres://...@localhost:5440/appuser` | PostgreSQL DSN |
| `COLLECTOR_INSTANCE_ID` | `host-pid-uuid` | Instance ID used for `lock_id` |
| `COLLECTOR_WORKERS` | `8` | Worker pool size (global concurrency) |
| `COLLECTOR_CLAIM_BATCH` | `32` | Max tasks per claim |
| `COLLECTOR_POLL_INTERVAL` | `2s` | How often the DB is polled for due tasks |
| `COLLECTOR_LEASE_DURATION` | `5m` | Lock lifetime |
| `COLLECTOR_OBSERVATION_TIMEOUT` | `5m` | Timeout for one observation |
| `COLLECTOR_SAVE_TIMEOUT` | `30s` | Timeout for saving a result |
| `COLLECTOR_SHUTDOWN_TIMEOUT` | `30s` | Graceful shutdown timeout |
| `COLLECTOR_MAX_BODY_BYTES` | `512MiB` | Response body size limit |
| `COLLECTOR_MAX_HTML_BYTES` | `10MiB` | Page size limit for `html_element` |
| `COLLECTOR_PER_HOST_RPS` | `1` | Requests per second per host |
| `COLLECTOR_PER_HOST_BURST` | `2` | Burst per host |
| `COLLECTOR_PER_HOST_CONCURRENCY` | `2` | Concurrent requests per host |
| `COLLECTOR_MAX_LIMITER_DELAY` | `2s` | Max limiter wait before requeue |
| `COLLECTOR_ALLOW_PRIVATE_ADDRESSES` | `false` | Turns off SSRF protection for private/loopback addresses. **Only for local load tests** (`load-test/`), never enable in production |
| `COLLECTOR_YOUTUBE_API_KEY` | — | YouTube Data API v3 key (`YOUTUBE_API_KEY` is read too) |
| `COLLECTOR_NOTIFICATIONS_ENABLED` | `true` | Publish notification events to RabbitMQ |
| `COLLECTOR_RABBITMQ_URL` | `amqp://webobserver:webobserver@localhost:5672/` | RabbitMQ AMQP URL |
| `COLLECTOR_RABBITMQ_EXCHANGE` | `web-observer.notifications` | Notification exchange |
| `COLLECTOR_RABBITMQ_QUEUE` | `web-observer.notifications.email` | Notification queue |
| `COLLECTOR_RABBITMQ_ROUTING_KEY` | `email` | Notification routing key |
| `S3_ENDPOINT`, `S3_ACCESS_KEY`, ... | — | S3/RustFS settings |

## Notification triggers

After an observation is saved, the collector picks a strategy by
`templates.trigger` and publishes an event to RabbitMQ if the trigger fires:

- `file_sha256_changed` — the SHA-256 of the current file differs from the
  previous snapshot (the first observation and a `304 Not Modified` response
  don't count as a change);
- `youtube_video_unavailable` — the playlist diff has videos that became
  unavailable (`unavailable`), i.e. a video was available in the previous
  snapshot and is now `private`/`privacyStatusUnspecified`;
- `html_element_value_changed` — the element's `textContent` changed in the diff,
  with whitespace normalized (including the element appearing or
  disappearing). Changes to attributes/markup only, with the same text, don't
  fire the trigger.

The event carries the recipient, template, resource and change details.
`core-api` reads the queue and sends the email over SMTP.

## YouTube playlists

The `youtube_playlist` template uses the official YouTube Data API v3 client
(`google.golang.org/api/youtube/v3`) and needs `COLLECTOR_YOUTUBE_API_KEY`. The
observer fetches every page of the playlist (`PlaylistItems.list`) and stores
the current state of each video. Video states (`video_states`) are not tied to
a user: if a video becomes unavailable, its saved version is available to every
playlist that contains the same `videoId`.

The `private` and `privacyStatusUnspecified` statuses count as unavailable.
The template doesn't support saving content to S3.

## HTML elements

The `html_element` template downloads the page, finds the element by XPath and
stores its `innerHTML`, `outerHTML` and `textContent` in PostgreSQL.

- JavaScript is not executed: elements created by page scripts won't be found.
- If the expression matches several elements, the first one is used.
- If the element is not found, the observation is still saved
  (`found = false`). Error responses count as a failed observation, same as for
  files.
- Any difference in `outerHTML` counts as a change. The `textChanged` flag
  shows whether the text changed, ignoring whitespace.
- The element's `outerHTML` can't be larger than 1 MiB.

## Tests

Unit tests have no external dependencies:

```sh
go test ./...
```

Store integration tests (`internal/store`) check the claim/lease/persist logic
against a real PostgreSQL. They are skipped unless the variable is set:

```sh
COLLECTOR_INTEGRATION=1 go test ./internal/store/...
```

The tests use the local dev database from `deploy/compose.yaml` and its seed
data (a user and a template), so only run them against the dev database. While
the test runs, other people's overdue resources may get an `instance-1` lease;
it expires after a minute.
