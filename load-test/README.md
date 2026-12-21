**English** | [Русский](README.ru.md)

# WebObserver load tests

Isolated load-testing stack for two questions:

1. Does the Go collector scale with worker/instance concurrency while keeping
   PostgreSQL transactions short?
2. Does `core-api` read/write splitting actually protect read latency when the
   collector is writing heavily to the PostgreSQL master?

k6 drives HTTP traffic against `core-api`. The collector has no HTTP API, so its
load comes from many seeded due `tracked_resources` observing a deterministic
local `target` service. A separate A/B switch forces `core-api` reads either to
the replicas (`split on`) or to the master (`split off`) while everything else
stays the same.

## What gets started

`compose.yaml` is a standalone Compose project (`web-observer-load-test`) with
its own containers, network, and volumes. It does not touch the dev stack from
`deploy/compose.yaml`.

- `postgres0` — master, exposed on `127.0.0.1:15440`
- `postgres1`, `postgres2` — read-only streaming standbys, on `15441`/`15442`
- `target` — deterministic Go HTTP origin (`/file/{id}`), configurable latency,
  body size, ETag/304 behavior, and optional content changes
- `core-api` — API under test, exposed on `127.0.0.1:18080`
- `collector` — collector under test, scalable via `--scale`
- `k6` — profiling-only tool container (`grafana/k6:0.55.0`), run on demand

### Collector test-only flag

The collector's normal SSRF protection blocks private/loopback addresses, which
would make the synthetic target unreachable from Docker. The collector now has
`COLLECTOR_ALLOW_PRIVATE_ADDRESSES` (default `false`), wired to
`fetch.Options.AllowPrivate`. The load-test compose sets it to `true` and logs
a warning on collector startup. Never enable it in production.

## Prerequisites

- Docker with Compose v2 (`docker compose`)
- `curl` and `bash` on the host (for the scripts)
- optional: `jq` for inspecting `results/*/summary.json`

No local Go/.NET/PostgreSQL installation is required.

## Quick start

From `load-test/`:

```sh
./scripts/run.sh up
./scripts/run.sh seed 200
./scripts/run.sh smoke
```

If you want to override defaults, copy `.env.example` to `.env` (ignored by
git). All values are optional.

### Commands

```sh
./scripts/run.sh up                                   # build + start stack, wait for API/replicas
./scripts/run.sh down [-v]                            # stop stack; -v removes DB volumes
./scripts/run.sh seed [count] [cron]                  # create/update due file resources
./scripts/run.sh reset                                # delete all load-test user's resources
./scripts/run.sh smoke                                # k6 smoke test
./scripts/run.sh run [options]                        # one measured run
./scripts/run.sh matrix [run options]                 # 4-case split/collector matrix
./scripts/run.sh report [results-dir]                 # rebuild results/report.html
```

`run` and `matrix` automatically rebuild the HTML report when they finish.
The report is self-contained (no CDN, no server needed): open
`results/report.html` in a browser, or serve it with
`python3 -m http.server -d results 8000`.

`run` options:

| Option | Default | Meaning |
|---|---|---|
| `--name NAME` | timestamp | label / result directory name |
| `--scenario read\|mixed` | `read` | k6 read-only or read+create workload |
| `--split on\|off` | `on` | `core-api` `ReadDb` → replicas or master only |
| `--collector on\|off` | `on` | whether collector runs during the test |
| `--count N` | `200` | seeded due resources |
| `--duration DUR` | `30s` | k6 scenario duration |
| `--rate N` | `100` | k6 arrival rate (requests/s) |
| `--warmup DUR` | `10s` | wait after seeding (collector warmup / replica catch-up) |
| `--write-ratio F` | `0.1` | create fraction in `mixed` scenario |
| `--workers N` | compose default `8` | collector `COLLECTOR_WORKERS` |
| `--instances N` | `1` | collector replicas (`--scale collector=N`) |
| `--sized on\|off` | `off` (or `LOADTEST_SIZED`) | apply container CPU/memory limits from `compose.limits.yaml` |
| `--no-reset` | off | reuse existing seeded resources |

Each `run` recreates `core-api` with the chosen read connection string,
stops the collector, resets and re-seeds load-test resources, starts the
collector with the requested concurrency, waits, then runs k6 while sampling
PostgreSQL and container stats.

### Sizing profile (contention on purpose)

An unconstrained stack on a modern laptop/server rarely saturates: at
`--rate 1000` everything sits around 2–3 cores total, p95 stays ~2 ms and the
split-on/off difference is noise. To measure behaviour under contention, apply
the sizing overlay:

```sh
./scripts/run.sh matrix --sized on --duration 30s --rate 1000 --count 500
```

`--sized on` adds `compose.limits.yaml`, which caps the SUT containers
(defaults in `.env.example`: Postgres nodes 2 CPU / 2 GB, `core-api` 2 CPU /
1 GB, `collector` 1 CPU / 512 MB). `k6`, `target` and the stats sampler are
intentionally left unconstrained so the load generator is never the bottleneck.
Override any limit via `PG0_CPUS`, `PG0_MEM`, `API_CPUS`, `API_MEM`,
`COLLECTOR_CPUS`, `COLLECTOR_MEM`, … in `.env` or the environment, and match
them to real production sizing where possible. Toggling the profile recreates
only the affected containers; Postgres volumes persist.

`meta.txt` records `sized=` and `limits=`, the report pairs split-on/off only
within the same sizing, and `container-stats.csv` additionally records the
cumulative cgroup CFS counters (`usage_usec`, `nr_periods`, `nr_throttled`,
`throttled_usec`) so the report can show CPU throttling (`CPU throttled` is the
share of 100 ms CFS periods in which the cgroup was throttled). If p95/p99
rises while `CPU throttled` is high, part of the latency is the CFS quota, not
your code — prefer limiting budgets that are not right at the job's CPU need,
or pin cores instead.

Note that sizing only helps if the workload can actually drive the budget:
with `--workers 8` and 50 ms target latency the collector is worker-bound at
~160–230 obs/s regardless of CPU limits. Raise `--workers` (or lower
`TARGET_LATENCY`) when the collector is meant to saturate the database.

## Main scenario: read/write splitting

Run the full A/B matrix (baseline without collector, then with collector write
load; reads through replicas vs forced to master):

```sh
./scripts/run.sh matrix --duration 30s --rate 200 --count 300 --warmup 10s
```

It produces four result directories under `results/`:

1. `baseline-split-on` — API reads through replicas, collector off
2. `baseline-split-off` — API reads forced to master, collector off
3. `contended-split-on` — API reads through replicas, collector writing
4. `contended-split-off` — API reads forced to master, collector writing

What to look for in `summary.json` / `k6.log`:

- `http_req_duration` p95/p99 and per-endpoint trends
  (`list_tracked_resources_duration`, `get_tracked_resource_duration`,
  `list_observations_duration`, `get_templates_duration`)
- `http_req_failed` rate / timeout errors

And in `db-stats.csv`:

- `xact_commit` growth per node during the test: with split on, read
  transactions should show up on `postgres1`/`postgres2`; with split off they
  land on `postgres0` together with collector writes
- `tup_inserted`/`tup_updated` on `postgres0` reflect observations, snapshots,
  diffs and resource updates from the collector
- `replay_lag_ms` shows how far standbys trail the master during writes
- `container-stats.csv` gives CPU/memory per container plus cumulative CFS
  throttling counters (`usage_usec`, `nr_periods`, `nr_throttled`,
  `throttled_usec`); watch `postgres0` and `core-api` especially
- `meta.txt` records `sized=` / `limits=` so sized and unsized runs are not
  confused; the report shows the profile per run and in split-on/off pair cards

Expected outcome: splitting helps most when collector writes compete with
`core-api` reads on the master — split-on should keep read p95/p99 lower and
avoid master CPU/IO becoming the shared bottleneck. If the machine/rates are
too low to saturate anything, increase `--rate`, `--count`, or collector
workers before drawing conclusions. Run each case 2–3 times and compare medians;
CPU scheduling on a laptop is noisy.

## Collector concurrency scenarios

The seed cron defaults to `* * * * * *` (every second), so with `--count N` the
collector wants roughly `N` observations/second. Per-host limits are raised in
the load-test compose so the worker pool/DB is the limiter, not the token
bucket.

Worker pool scaling (same target latency, vary Go workers):

```sh
for w in 1 4 8 16 32; do
  ./scripts/run.sh run \
    --name "workers-$w" \
    --collector on --split on \
    --workers "$w" --count 300 --rate 50 --duration 20s --warmup 5s
done
```

Compare `postgres0` `tup_inserted`/`tup_updated` deltas and `container-stats`
CPU across runs. Target latency is 50ms by default; with 1 worker expect roughly
20 obs/s, with 8 workers roughly 160 obs/s (until DB/target saturates). Keep
`--count` at least the per-second observation capacity you want to sustain.

Multiple collector instances (tests `SELECT ... FOR UPDATE SKIP LOCKED` and
leases):

```sh
for i in 1 2 3; do
  ./scripts/run.sh run \
    --name "instances-$i" \
    --collector on --split on \
    --instances "$i" --count 300 --rate 50 --duration 20s --warmup 5s
done
```

Throughput should increase with instances without double-observing resources.
To inspect correctness directly, compare observation counts vs expected
resource schedule windows, or look at collector logs for duplicate/lease
warnings.

Mixed API writes + reads (write ratio 10% by default):

```sh
./scripts/run.sh run --name mixed-split-on --scenario mixed --split on \
  --collector on --rate 100 --duration 30s --count 200
```

Created resources use a yearly cron so k6-created resources do not add extra
collector work during the run. `reset` removes them on the next run.

## Visualizing results

Every `run`/`matrix` finishes by generating `results/report.html` from all
directories under `results/`. Rebuild it explicitly after editing/removing runs:

```sh
./scripts/run.sh report
# or point it at another results tree:
python3 scripts/report.py /path/to/results -o /tmp/report.html
```

The report is a single static HTML file with inline data and charts:

- **Split effect (A/B)** — pairs `*-split-on` with `*-split-off` and shows the
  p95 delta, master commit throughput, and failed-request rate side by side
- **Run comparison** — one row per run: profile (sized/unsized), requests/s,
  failure rate, p50/p95/p99, commits/inserts per node, average container CPU,
  CPU throttling, k6 status
- **Read latency / DB commit charts** — bar charts comparing every run
- **Run detail** — pick a run to see per-second DB commits, replication lag,
  and container CPU timelines
- **Endpoint latency** — worst per-endpoint p95/p99 across runs

Only benchmark runs (directories with both `summary.json` and `meta.txt`) are
included, so the `smoke` directory does not skew comparisons. Runs without
`db-stats.csv`/`container-stats.csv` still appear in the comparison table but
have empty detail charts. Requires `python3` (standard library only).

## Result directory contents

`results/<label>/`:

- `summary.json` — custom k6 summary: `meta`, all metric values, and thresholds
- `k6.log` — k6 console output including threshold pass/fail
- `db-stats.csv` — per-second `pg_stat_database`, `pg_stat_activity`,
  `pg_stat_user_tables`, and replication lag samples for all three nodes
- `container-stats.csv` — CPU/memory percentages from `docker stats`
- `meta.txt` — scenario, split/collector mode, sized profile and limits, seed
  count, rate, duration, worker/instance config, timestamps, k6 exit code
- `stats.log` — sampler stderr/errors (should normally be empty)

Thresholds can be tuned with env vars when calling `run`/`matrix` (passed into
k6): `P95_THRESHOLD_MS` (default 2000), `FAIL_RATE_THRESHOLD` (0.01),
`PRE_ALLOCATED_VUS`, `MAX_VUS`.

## Notes and limitations

- The load-test user (`lt-user@example.com`) and all its tracked resources are
  managed by `seed`/`reset`; `reset` deletes only that user's resources. The
  user row itself is kept.
- `seed` creates resources directly in the master DB and `ensure_loadtest_user`
  uses the API; sign-in is retried to tolerate replica lag.
- Scenarios intentionally keep `save_to_storage=false` and do not call YouTube
  or RustFS so results isolate collector concurrency + PostgreSQL contention.
  A content-change scenario can be run by setting `TARGET_CHANGE_INTERVAL=2s`
  in `.env` and recreating `target` to exercise diff inserts.
- PostgreSQL uses default `max_connections=100`. Very high k6 rates and many
  collector instances can hit connection limits; lower rates or tune Postgres
  config for your machine.
- `./scripts/run.sh down -v` wipes only the load-test volumes and restores a
  clean start (useful after changing Postgres settings).
