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
printf 'timestamp,container,cpu_percent,mem_percent,usage_usec,nr_periods,nr_throttled,throttled_usec\n' > "$CONTAINER_CSV"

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

# Read cumulative CFS bandwidth counters for a container's cgroup so reports
# can show whether a CPU limit actually throttled it.
cgroup_cpu_stat() {
  local pid="${1:-}" rel file usage_ns
  if [[ -z "$pid" || "$pid" == "0" ]]; then
    printf ',,,'
    return 0
  fi

  # cgroup v2 (unified hierarchy): "0::<path>"
  rel="$(awk -F: '$1 == "0" { print $3; exit }' "/proc/$pid/cgroup" 2>/dev/null || true)"
  file="/sys/fs/cgroup${rel}/cpu.stat"
  if [[ -n "$rel" && -r "$file" ]]; then
    awk '
      { v[$1] = $2 }
      END {
        printf "%s,%s,%s,%s", v["usage_usec"] + 0, v["nr_periods"] + 0, v["nr_throttled"] + 0, v["throttled_usec"] + 0
      }
    ' "$file"
    return 0
  fi

  # cgroup v1 fallback: cpuacct usage (ns) + cpu.stat throttled_time (ns).
  rel="$(awk -F: '$2 ~ /(^|,)cpuacct(,|$)/ { print $3; exit }' "/proc/$pid/cgroup" 2>/dev/null || true)"
  if [[ -n "$rel" ]]; then
    usage_ns="$(cat "/sys/fs/cgroup/cpu,cpuacct${rel}/cpuacct.usage" 2>/dev/null || echo 0)"
    file="/sys/fs/cgroup/cpu,cpuacct${rel}/cpu.stat"
    if [[ -r "$file" ]]; then
      awk -v usage_ns="$usage_ns" '
        { v[$1] = $2 }
        END {
          printf "%s,%s,%s,%s", int(usage_ns / 1000), v["nr_periods"] + 0, v["nr_throttled"] + 0, int((v["throttled_time"] + 0) / 1000)
        }
      ' "$file"
      return 0
    fi
  fi

  printf ',,,'
  return 0
}

sample_containers() {
  local ts="$1" name pid cpu mem stat
  local ids=()
  mapfile -t ids < <(docker ps -q --filter label=com.docker.compose.project=web-observer-load-test)
  if (( ${#ids[@]} == 0 )); then
    return
  fi

  declare -A pids=()
  while read -r name pid; do
    [[ -n "$name" ]] && pids["$name"]="$pid"
  done < <(docker inspect -f '{{.Name}} {{.State.Pid}}' "${ids[@]}" 2>/dev/null | sed 's#^/##')

  while IFS=, read -r name cpu mem; do
    [[ -n "$name" ]] || continue
    stat="$(cgroup_cpu_stat "${pids[$name]:-}")"
    printf '%s,%s,%s,%s,%s\n' "$ts" "$name" "$cpu" "$mem" "$stat" >> "$CONTAINER_CSV" || true
  done < <(docker stats --no-stream --format '{{.Name}},{{.CPUPerc}},{{.MemPerc}}' "${ids[@]}" 2>/dev/null || true)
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
