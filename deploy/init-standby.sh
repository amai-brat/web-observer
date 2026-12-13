#!/bin/bash
set -euo pipefail

: "${PGDATA:?PGDATA is not set}"
PRIMARY_HOST="${PRIMARY_HOST:-postgres0}"
PRIMARY_PORT="${PRIMARY_PORT:-5432}"
REPLICATION_USER="${REPLICATION_USER:-replicator}"
: "${REPLICATION_PASSWORD:?REPLICATION_PASSWORD is not set}"

# Контейнер стартует от root — готовим каталог данных и отдаём его postgres
if [ "$(id -u)" = "0" ]; then
    mkdir -p "$PGDATA"
    chmod 700 "$PGDATA"
    chown -R postgres:postgres "$PGDATA"
    exec gosu postgres bash "$0" "$@"
fi

# Ждём, когда мастер начнёт принимать подключения
until pg_isready -h "$PRIMARY_HOST" -p "$PRIMARY_PORT" -U "$REPLICATION_USER" -d postgres >/dev/null 2>&1; do
    echo "Waiting for primary ${PRIMARY_HOST}:${PRIMARY_PORT}..."
    sleep 2
done

if [ -s "$PGDATA/PG_VERSION" ] && [ -f "$PGDATA/standby.signal" ]; then
    echo "Existing standby data directory found, starting without re-clone"
else
    # Копируем базовый бэкап с мастера и включаем потоковую репликацию (-R)
    rm -rf "${PGDATA:?}"/*
    PGPASSWORD="$REPLICATION_PASSWORD" pg_basebackup \
        -h "$PRIMARY_HOST" \
        -p "$PRIMARY_PORT" \
        -U "$REPLICATION_USER" \
        -D "$PGDATA" \
        -Fp -Xs -R -P
fi

# postgres требует права 0700 на каталог данных
chmod 700 "$PGDATA"

# Пароль нужен postmaster'у для подключения к мастеру (primary_conninfo)
export PGPASSWORD="$REPLICATION_PASSWORD"

# Standby всегда read-only (hot standby), поэтому ReadDb в core-api можно
# направлять на этот экземпляр
exec postgres -D "$PGDATA" -c hot_standby=on
