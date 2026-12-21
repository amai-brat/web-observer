#!/usr/bin/env bash

set -euo pipefail

# shellcheck source=common.sh
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'USAGE'
Usage:
  ./scripts/run.sh up
  ./scripts/run.sh down [-v]
  ./scripts/run.sh seed [count] [cron]
  ./scripts/run.sh reset
  ./scripts/run.sh smoke
  ./scripts/run.sh run [options]
  ./scripts/run.sh matrix [options]
  ./scripts/run.sh report [results-dir]

Commands:
  up        Build and start the isolated load-test stack.
  down      Stop the stack (pass -v to remove volumes).
  seed      Create/update N due file resources for the load-test user.
  reset     Delete all tracked resources owned by the load-test user.
  smoke     Run k6 smoke test against the API.
  run       Run one benchmark case and store results under results/.
  matrix    Run baseline and contended split-on/split-off API cases.
  report    Build results/report.html from all result directories.

run options:
  --name NAME           Result directory label (default: timestamp)
  --scenario read|mixed k6 workload (default: read)
  --split on|off        core-api ReadDb: replicas (on) or master only (off), default on
  --collector on|off    Run collector during the test (default: on)
  --count N             Seeded tracked resources (default: 200)
  --duration DUR        k6 scenario duration (default: 30s)
  --rate N              k6 arrival rate requests/sec (default: 100)
  --warmup DUR          Seconds to wait after seeding (default: 10s)
  --write-ratio F       Write fraction for mixed scenario (default: 0.1)
  --workers N           Override collector COLLECTOR_WORKERS
  --instances N         Scale collector to N instances (default: 1)
  --sized on|off        Apply container CPU/memory limits (default: from LOADTEST_SIZED, off)
  --no-reset            Reuse existing seeded resources
USAGE
}

command="${1:-}"
case "$command" in
  ""|-h|--help)
    usage
    exit 0
    ;;
esac
shift

wait_for_stack() {
  wait_for_api
  wait_for_replicas
}

generate_report() {
  if command -v python3 >/dev/null 2>&1; then
    python3 "$ROOT/scripts/report.py" "$ROOT/results"
  else
    echo "python3 not found; skipping HTML report" >&2
  fi
}

parse_duration_seconds() {
  # Supports s/m durations used by the load scripts.
  local value="$1"
  if [[ "$value" =~ ^([0-9]+)$ ]]; then
    echo "$value"
  elif [[ "$value" =~ ^([0-9]+)s$ ]]; then
    echo "${BASH_REMATCH[1]}"
  elif [[ "$value" =~ ^([0-9]+)m$ ]]; then
    echo "$((BASH_REMATCH[1] * 60))"
  else
    echo "$value"
  fi
}

set_read_mode() {
  local mode="$1"
  local conn
  if [[ "$mode" == "on" ]]; then
    conn="Host=postgres1:5432,postgres2:5432,postgres0:5432;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD};Target Session Attributes=prefer-standby;Load Balance Hosts=true"
  elif [[ "$mode" == "off" ]]; then
    conn="Host=postgres0:5432;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}"
  else
    echo "invalid --split value: $mode (expected on|off)" >&2
    return 1
  fi

  CORE_API_READ_DB="$conn" dc up -d --no-deps --force-recreate core-api >/dev/null
  wait_for_api
}

start_collector() {
  local workers="${1:-}"
  local instances="${2:-}"
  local args=(up -d --no-deps --force-recreate)

  if [[ -n "$workers" ]]; then
    export COLLECTOR_WORKERS="$workers"
  fi
  if [[ -n "$instances" ]]; then
    args+=(--scale "collector=$instances")
  fi
  args+=(collector)
  dc "${args[@]}" >/dev/null
}

stop_collector() {
  dc stop collector >/dev/null 2>&1 || true
}

run_smoke() {
  mkdir -p "$ROOT/results/smoke"
  local summary="$ROOT/results/smoke/summary.json"
  rm -f "$summary"
  dc run --rm --no-deps --user "$(id -u):$(id -g)" \
    -e SUMMARY_PATH=/results/smoke/summary.json \
    -e RUN_NAME=smoke \
    k6 run /scripts/smoke.js
  echo "summary: $summary"
}

run_bench() {
  local name=""
  local scenario="read"
  local split="on"
  local collector="on"
  local count="200"
  local duration="30s"
  local rate="100"
  local warmup="10s"
  local write_ratio="0.1"
  local workers=""
  local instances="1"
  local sized="$LOADTEST_SIZED"
  local do_reset="1"

  while (( $# > 0 )); do
    case "$1" in
      --name) name="${2:?}"; shift 2 ;;
      --scenario) scenario="${2:?}"; shift 2 ;;
      --split) split="${2:?}"; shift 2 ;;
      --collector) collector="${2:?}"; shift 2 ;;
      --count) count="${2:?}"; shift 2 ;;
      --duration) duration="${2:?}"; shift 2 ;;
      --rate) rate="${2:?}"; shift 2 ;;
      --warmup) warmup="${2:?}"; shift 2 ;;
      --write-ratio) write_ratio="${2:?}"; shift 2 ;;
      --workers) workers="${2:?}"; shift 2 ;;
      --instances) instances="${2:?}"; shift 2 ;;
      --sized) sized="${2:?}"; shift 2 ;;
      --no-reset) do_reset="0"; shift ;;
      *)
        echo "unknown run option: $1" >&2
        usage >&2
        return 1
        ;;
    esac
  done

  local k6_script
  case "$scenario" in
    read) k6_script="api-read.js" ;;
    mixed) k6_script="api-mixed.js" ;;
    *) echo "invalid --scenario value: $scenario (expected read|mixed)" >&2; return 1 ;;
  esac

  if [[ "$split" != "on" && "$split" != "off" ]]; then
    echo "invalid --split value: $split (expected on|off)" >&2
    return 1
  fi
  if [[ "$collector" != "on" && "$collector" != "off" ]]; then
    echo "invalid --collector value: $collector (expected on|off)" >&2
    return 1
  fi
  if [[ "$sized" != "on" && "$sized" != "off" ]]; then
    echo "invalid --sized value: $sized (expected on|off)" >&2
    return 1
  fi
  export LOADTEST_SIZED="$sized"

  wait_for_api
  ensure_limits

  local label="${name:-$(date -u +%Y%m%dT%H%M%SZ)-${scenario}-split-${split}-collector-${collector}}"
  local run_id="${label}"
  local out_dir="$ROOT/results/$run_id"
  if [[ -e "$out_dir" ]]; then
    run_id="$(date -u +%Y%m%dT%H%M%SZ)-$label"
    out_dir="$ROOT/results/$run_id"
    label="$run_id"
  fi
  mkdir -p "$out_dir"

  echo "==> configuring core-api read mode=$split"
  set_read_mode "$split"

  echo "==> resetting collector state (target collector=$collector)"
  stop_collector
  if [[ "$do_reset" == "1" ]]; then
    reset_load_data >/dev/null
    echo "==> seeding $count resources"
    seed_resources "$count" >/dev/null
  fi

  if [[ "$collector" == "on" ]]; then
    echo "==> starting collector${workers:+ workers=$workers}${instances:+ instances=$instances}"
    start_collector "$workers" "$instances"
  else
    echo "==> collector stays stopped"
  fi

  cat > "$out_dir/meta.txt" <<META
name=$label
scenario=$scenario
split=$split
collector=$collector
seed_count=$count
duration=$duration
rate=$rate
write_ratio=$write_ratio
warmup=$warmup
workers=${workers:-default}
instances=${instances:-default}
sized=$sized
limits=$(limits_spec)
started_at=$(date -u +%Y-%m-%dT%H:%M:%SZ)
META

  local warmup_seconds settle_seconds
  warmup_seconds="$(parse_duration_seconds "$warmup")"
  if [[ "$collector" == "on" ]]; then
    settle_seconds="$warmup_seconds"
  else
    settle_seconds="3"
  fi
  echo "==> waiting ${settle_seconds}s before test"
  sleep "$settle_seconds"

  echo "==> collecting DB/container stats"
  "$ROOT/scripts/collect-stats.sh" "$out_dir" 1 > "$out_dir/stats.log" 2>&1 &
  local stats_pid=$!
  cleanup_stats() {
    kill "$stats_pid" >/dev/null 2>&1 || true
    wait "$stats_pid" >/dev/null 2>&1 || true
  }
  trap cleanup_stats EXIT

  local k6_env=(
    -e "RUN_NAME=$label"
    -e "SCENARIO_NAME=$scenario"
    -e "READ_MODE=$split"
    -e "COLLECTOR_MODE=$collector"
    -e "SUMMARY_PATH=/results/$run_id/summary.json"
    -e "DURATION=$duration"
    -e "READ_RATE=$rate"
    -e "WRITE_RATIO=$write_ratio"
    -e "BASE_URL=http://core-api:8080"
    -e "LOADTEST_EMAIL=$LOADTEST_EMAIL"
    -e "LOADTEST_PASSWORD=$LOADTEST_PASSWORD"
  )
  local optional_env
  for optional_env in PRE_ALLOCATED_VUS MAX_VUS P95_THRESHOLD_MS FAIL_RATE_THRESHOLD TARGET_FILE_BASE_URL; do
    if [[ -n "${!optional_env:-}" ]]; then
      k6_env+=(-e "$optional_env=${!optional_env}")
    fi
  done

  echo "==> running k6 $k6_script (rate=$rate/s duration=$duration)"
  local k6_exit=0
  set +e
  dc run --rm --no-deps --user "$(id -u):$(id -g)" "${k6_env[@]}" k6 run "/scripts/$k6_script" 2>&1 | tee "$out_dir/k6.log"
  k6_exit="${PIPESTATUS[0]}"
  set -e

  cleanup_stats
  trap - EXIT

  {
    echo "finished_at=$(date -u +%Y-%m-%dT%H:%M:%SZ)"
    echo "k6_exit=$k6_exit"
  } >> "$out_dir/meta.txt"

  echo "==> results: $out_dir"
  generate_report
  if (( k6_exit != 0 )); then
    echo "k6 exited with status $k6_exit (thresholds failed or run error)" >&2
  fi
  return "$k6_exit"
}

case "$command" in
  up)
    dc up -d --build
    wait_for_stack
    echo "stack is up; API: $API_URL"
    echo "next: ./scripts/run.sh seed 200 && ./scripts/run.sh smoke"
    ;;
  down)
    dc down "$@"
    ;;
  seed)
    wait_for_api
    seed_resources "${1:-200}" "${2:-* * * * * *}"
    ;;
  reset)
    wait_for_api
    reset_load_data
    ;;
  smoke)
    wait_for_api
    run_smoke
    ;;
  run)
    run_bench "$@"
    ;;
  matrix)
    matrix_exit=0
    for spec in \
      "baseline-split-on:on:off" \
      "baseline-split-off:off:off" \
      "contended-split-on:on:on" \
      "contended-split-off:off:on"; do
      IFS=':' read -r case_name split_mode collector_mode <<< "$spec"
      if ! "$ROOT/scripts/run.sh" run \
        --name "$case_name" \
        --scenario read \
        --split "$split_mode" \
        --collector "$collector_mode" \
        "$@"; then
        matrix_exit=1
      fi
    done
    generate_report
    exit "$matrix_exit"
    ;;
  report)
    generate_report
    ;;
  *)
    echo "unknown command: $command" >&2
    usage >&2
    exit 1
    ;;
esac
