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

dc() {
  docker compose -f "$ROOT/compose.yaml" "$@"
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
