#!/usr/bin/env bash

set -euo pipefail

# shellcheck source=common.sh
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

OUT_DIR="${1:?usage: collect-stats.sh <output-dir> [interval-seconds]}"
INTERVAL="${2:-1}"
mkdir -p "$OUT_DIR"

DB_CSV="$OUT_DIR/db-stats.csv"
CONTAINER_CSV="$OUT_DIR/container-stats.csv"

printf 'timestamp,node,xact_commit,xact_rollback,connections,active_connections,tup_inserted,tup_updated,tup_deleted,replay_lag_ms,active_query_ms\n' > "$DB_CSV"
printf 'timestamp,container,cpu_percent,mem_percent\n' > "$CONTAINER_CSV"

running=1
container_pid=""
cleanup() {
  running=0
  if [[ -n "$container_pid" ]]; then
    kill "$container_pid" >/dev/null 2>&1 || true
    wait "$container_pid" >/dev/null 2>&1 || true
  fi
}
trap cleanup TERM INT

common_sql_prefix="SELECT
  (SELECT coalesce(sum(xact_commit),0) FROM pg_stat_database WHERE datname=current_database()),
  (SELECT coalesce(sum(xact_rollback),0) FROM pg_stat_database WHERE datname=current_database()),
  (SELECT count(*) FROM pg_stat_activity WHERE datname=current_database()),
  (SELECT count(*) FROM pg_stat_activity WHERE datname=current_database() AND state='active'),
  (SELECT coalesce(sum(n_tup_ins),0) FROM pg_stat_user_tables),
  (SELECT coalesce(sum(n_tup_upd),0) FROM pg_stat_user_tables),
  (SELECT coalesce(sum(n_tup_del),0) FROM pg_stat_user_tables),"

master_lag_sql="  (SELECT coalesce(max(extract(epoch FROM replay_lag) * 1000), 0)::bigint FROM pg_stat_replication),"
replica_lag_sql="  (CASE WHEN pg_last_wal_receive_lsn() = pg_last_wal_replay_lsn() THEN 0 ELSE greatest(0, coalesce(extract(epoch FROM (now() - pg_last_xact_replay_timestamp())) * 1000, 0))::bigint END),"

tail_sql="  (SELECT coalesce(sum(extract(epoch FROM (now() - query_start)) * 1000), 0)::bigint
   FROM pg_stat_activity
   WHERE datname=current_database() AND state='active' AND pid <> pg_backend_pid());"

master_sql="${common_sql_prefix}${master_lag_sql}${tail_sql}"
replica_sql="${common_sql_prefix}${replica_lag_sql}${tail_sql}"

sample_db() {
  local node="$1"
  local sql="$2"
  local ts="$3"
  local row
  row="$(dc exec -T -e "PGPASSWORD=$POSTGRES_PASSWORD" "$node" \
    psql -At -F',' -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$sql" 2>/dev/null | head -n 1 || true)"
  if [[ -n "$row" ]]; then
    printf '%s,%s,%s\n' "$ts" "$node" "$row" >> "$DB_CSV"
  fi
}

sample_containers() {
  local ts="$1"
  local ids=()
  mapfile -t ids < <(docker ps -q --filter label=com.docker.compose.project=web-observer-load-test)
  if (( ${#ids[@]} == 0 )); then
    return
  fi
  docker stats --no-stream --format '{{.Name}},{{.CPUPerc}},{{.MemPerc}}' "${ids[@]}" 2>/dev/null \
    | awk -v ts="$ts" 'BEGIN { FS=","; OFS="," } { print ts, $1, $2, $3 }' >> "$CONTAINER_CSV" || true
}

(
  while :; do
    sample_containers "$(date -u +%Y-%m-%dT%H:%M:%SZ)"
    sleep 2
  done
) &
container_pid=$!

while (( running == 1 )); do
  ts="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
  sample_db postgres0 "$master_sql" "$ts"
  sample_db postgres1 "$replica_sql" "$ts"
  sample_db postgres2 "$replica_sql" "$ts"
  sleep "$INTERVAL"
done
