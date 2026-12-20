#!/usr/bin/env bash

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

if [[ -f "$ROOT/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$ROOT/.env"
  set +a
fi

POSTGRES_USER="${POSTGRES_USER:-appuser}"
POSTGRES_PASSWORD="${POSTGRES_PASSWORD:-app_password}"
POSTGRES_DB="${POSTGRES_DB:-appuser}"
LOADTEST_EMAIL="${LOADTEST_EMAIL:-lt-user@example.com}"
LOADTEST_PASSWORD="${LOADTEST_PASSWORD:-LoadTest123!}"
LOADTEST_API_PORT="${LOADTEST_API_PORT:-18080}"
API_URL="http://127.0.0.1:${LOADTEST_API_PORT}"

# Optional container sizing profile. "on" applies compose.limits.yaml; the
# defaults below can be overridden in .env or the environment.
LOADTEST_SIZED="${LOADTEST_SIZED:-off}"
export PG0_CPUS="${PG0_CPUS:-2}"            PG0_MEM="${PG0_MEM:-2g}"
export PG1_CPUS="${PG1_CPUS:-2}"            PG1_MEM="${PG1_MEM:-2g}"
export PG2_CPUS="${PG2_CPUS:-2}"            PG2_MEM="${PG2_MEM:-2g}"
export API_CPUS="${API_CPUS:-2}"            API_MEM="${API_MEM:-1g}"
export COLLECTOR_CPUS="${COLLECTOR_CPUS:-1}" COLLECTOR_MEM="${COLLECTOR_MEM:-512m}"

sized_enabled() {
  [[ "$LOADTEST_SIZED" == "on" ]]
}

# Human-readable limits for meta.txt; "none" when the stack is unconstrained.
limits_spec() {
  if ! sized_enabled; then
    echo "none"
    return 0
  fi
  printf 'postgres0:cpus=%s,mem=%s;postgres1:cpus=%s,mem=%s;postgres2:cpus=%s,mem=%s;core-api:cpus=%s,mem=%s;collector:cpus=%s,mem=%s\n' \
    "$PG0_CPUS" "$PG0_MEM" "$PG1_CPUS" "$PG1_MEM" "$PG2_CPUS" "$PG2_MEM" \
    "$API_CPUS" "$API_MEM" "$COLLECTOR_CPUS" "$COLLECTOR_MEM"
}

cpus_to_nano() {
  awk -v c="$1" 'BEGIN { printf "%.0f", c * 1000000000 }'
}

mem_to_bytes() {
  awk -v m="$1" 'BEGIN {
    mult = 1
    if (m ~ /[gG]$/) mult = 1073741824
    else if (m ~ /[mM]$/) mult = 1048576
    else if (m ~ /[kK]$/) mult = 1024
    sub(/[a-zA-Z]+$/, "", m)
    printf "%.0f", m * mult
  }'
}

dc() {
  local compose_args=(-f "$ROOT/compose.yaml")
  if sized_enabled; then
    compose_args+=(-f "$ROOT/compose.limits.yaml")
  fi
  docker compose "${compose_args[@]}" "$@"
}

# Desired cpu/mem limits for a service under the active profile.
service_limits() {
  local service="$1"
  if ! sized_enabled; then
    echo "0 0"
    return 0
  fi
  case "$service" in
    postgres0) echo "$PG0_CPUS $PG0_MEM" ;;
    postgres1) echo "$PG1_CPUS $PG1_MEM" ;;
    postgres2) echo "$PG2_CPUS $PG2_MEM" ;;
    core-api)  echo "$API_CPUS $API_MEM" ;;
    collector) echo "$COLLECTOR_CPUS $COLLECTOR_MEM" ;;
    *) echo "0 0" ;;
  esac
}

# Recreate data-plane containers whose cgroup limits do not match the active
# profile (e.g. toggling --sized on/off between runs). Volume data persists.
ensure_limits() {
  local service cid cpus mem want_nano want_mem nano mem_bytes
  local -a recreate=()
  for service in postgres0 postgres1 postgres2; do
    cid="$(dc ps -q "$service" 2>/dev/null | head -n 1 || true)"
    [[ -n "$cid" ]] || continue
    read -r cpus mem <<< "$(service_limits "$service")"
    want_nano="$(cpus_to_nano "$cpus")"
    want_mem="$(mem_to_bytes "$mem")"
    read -r nano mem_bytes <<< "$(docker inspect -f '{{.HostConfig.NanoCpus}} {{.HostConfig.Memory}}' "$cid" 2>/dev/null || echo '0 0')"
    if [[ "$nano" != "$want_nano" || "$mem_bytes" != "$want_mem" ]]; then
      recreate+=("$service")
    fi
  done

  if (( ${#recreate[@]} == 0 )); then
    return 0
  fi
  echo "==> applying container limits to ${recreate[*]} (sized=$LOADTEST_SIZED)"
  dc up -d --no-deps --force-recreate "${recreate[@]}" >/dev/null
  wait_for_api
  wait_for_replicas
}

psql_node() {
  local node="$1"
  shift
  dc exec -T -e "PGPASSWORD=$POSTGRES_PASSWORD" "$node" \
    psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"
}

wait_for_api() {
  local attempts="${1:-120}"
  local i code
  for ((i = 1; i <= attempts; i++)); do
    code="$(curl -s -o /dev/null -w '%{http_code}' -X POST \
      -H 'Content-Type: application/json' \
      -d '{"email":"probe@example.com","password":"probe"}' \
      "$API_URL/api/v1/auth/signin" || true)"
    if [[ "$code" == "400" || "$code" == "401" ]]; then
      return 0
    fi
    sleep 1
  done
  echo "core-api did not become ready at $API_URL" >&2
  return 1
}

wait_for_replicas() {
  local node i in_recovery
  for node in postgres1 postgres2; do
    in_recovery=""
    for ((i = 1; i <= 120; i++)); do
      in_recovery="$(psql_node "$node" -Atc 'SELECT pg_is_in_recovery()' 2>/dev/null | tr -d '[:space:]' || true)"
      if [[ "$in_recovery" == "t" ]]; then
        break
      fi
      sleep 1
    done
    if [[ "$in_recovery" != "t" ]]; then
      echo "$node is not in recovery (standby) mode" >&2
      return 1
    fi
  done
}

ensure_loadtest_user() {
  local code attempt
  local body
  body="$(printf '{"name":"Load Test","email":"%s","password":"%s"}' "$LOADTEST_EMAIL" "$LOADTEST_PASSWORD")"

  code="000"
  for ((attempt = 1; attempt <= 60; attempt++)); do
    code="$(curl -s -o /dev/null -w '%{http_code}' -X POST \
      -H 'Content-Type: application/json' -d "$body" \
      "$API_URL/api/v1/auth/signup" || true)"
    if [[ "$code" == "204" || "$code" == "409" ]]; then
      break
    fi
    sleep 0.5
  done
  if [[ "$code" != "204" && "$code" != "409" ]]; then
    echo "unable to create load-test user: HTTP $code" >&2
    return 1
  fi

  # Sign-in reads through replicas; wait until the user is visible there.
  local signin_body
  signin_body="$(printf '{"email":"%s","password":"%s"}' "$LOADTEST_EMAIL" "$LOADTEST_PASSWORD")"
  for ((attempt = 1; attempt <= 60; attempt++)); do
    code="$(curl -s -o /dev/null -w '%{http_code}' -X POST \
      -H 'Content-Type: application/json' -d "$signin_body" \
      "$API_URL/api/v1/auth/signin" || true)"
    if [[ "$code" == "200" ]]; then
      return 0
    fi
    sleep 0.5
  done
  echo "load-test user was created but cannot sign in on replicas (HTTP $code)" >&2
  return 1
}

seed_resources() {
  local count="${1:-200}"
  local cron="${2:-* * * * * *}"

  ensure_loadtest_user
  psql_node postgres0 \
    -v "email=$LOADTEST_EMAIL" \
    -v "count=$count" \
    -v "cron=$cron" \
    -f - < "$ROOT/sql/seed.sql"
}

reset_load_data() {
  psql_node postgres0 \
    -v "email=$LOADTEST_EMAIL" \
    -f - < "$ROOT/sql/reset-load.sql"
}
