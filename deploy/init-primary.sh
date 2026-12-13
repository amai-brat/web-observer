#!/bin/bash
set -e

REPLICATION_USER="${REPLICATION_USER:-replicator}"
REPLICATION_PASSWORD="${REPLICATION_PASSWORD:-replpassword}"

# Пользователь для потоковой репликации
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
    --set=repl_user="$REPLICATION_USER" \
    --set=repl_password="$REPLICATION_PASSWORD" <<-'EOSQL'
    CREATE ROLE :"repl_user" WITH REPLICATION LOGIN ENCRYPTED PASSWORD :'repl_password';
EOSQL

# Разрешаем standby-репликам подключаться к мастеру из docker-сети
if ! grep -qE "^host[[:space:]]+replication[[:space:]]+${REPLICATION_USER}[[:space:]]" "$PGDATA/pg_hba.conf"; then
    echo "host replication ${REPLICATION_USER} 0.0.0.0/0 scram-sha-256" >> "$PGDATA/pg_hba.conf"
    psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -c "SELECT pg_reload_conf();"
fi
