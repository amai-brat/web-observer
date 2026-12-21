[English](deployment.md) | **Русский**

# Запуск

## Что нужно

- Docker с Compose v2 (`docker compose`).
- Для разработки отдельных сервисов: .NET SDK 11 (`core-api`), Go 1.26
  (`collector`), Node.js 24 и pnpm (`frontend`).

## Запуск всего проекта

```sh
docker compose -f deploy/compose.yaml up --build
```

Поднимаются PostgreSQL (мастер и две реплики), RustFS, RabbitMQ, Mailpit,
`core-api`, `collector` и Caddy с собранным фронтендом. Миграции базы
применяет `core-api` при старте.

При первом запуске создайте bucket в RustFS: коллектор сам его не создаёт.
Откройте консоль <http://localhost:9001>, войдите как `rustfsadmin` /
`rustfsadmin` и создайте bucket `web-observer`.

На Windows скрипты `deploy/init-*.sh` должны быть с переводами строк LF. Если
git переделал их в CRLF (`core.autocrlf=true`), реплики не запустятся. Перед
клонированием выполните `git config --global core.autocrlf input` или
переключите переводы строк в редакторе.

## Адреса

| Адрес | Что там |
|---|---|
| `https://localhost/` | сайт |
| `https://localhost/api/*` | `core-api` |
| `https://localhost/web-observer/*` | S3 API RustFS (через Caddy) |
| `http://localhost:9001` | консоль RustFS |
| `http://localhost:8025` | Mailpit: все письма приложения |
| `http://localhost:15672` | панель RabbitMQ (`webobserver` / `webobserver`) |
| `localhost:5440` | PostgreSQL, мастер |
| `localhost:5441`, `localhost:5442` | PostgreSQL, реплики |

Для `localhost` Caddy выпускает сертификат своим внутренним CA, поэтому браузер
один раз попросит его принять. Для настоящего домена задайте `APP_HOST`, и
Caddy получит сертификат Let's Encrypt.

`core-api` ходит в RustFS по внутреннему адресу `http://rustfs:9000`, а в
ссылки на скачивание подставляет публичный `https://${APP_HOST}`. Caddy не
меняет путь `/{bucket}/{key}`, поэтому подпись ссылки остаётся верной.

## Настройки

Значения по умолчанию подходят для локального запуска. Чтобы поменять их,
создайте рядом с `deploy/compose.yaml` файл `.env`.

| Переменная | По умолчанию | Назначение |
|---|---|---|
| `APP_HOST` | `localhost` | домен сайта |
| `CADDY_HTTP_PORT`, `CADDY_HTTPS_PORT` | `80`, `443` | порты Caddy |
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB` | `appuser`, `app_password`, `appuser` | база данных |
| `REPLICATION_USER`, `REPLICATION_PASSWORD` | `replicator`, `replpassword` | пользователь репликации |
| `JWT_SECRET_KEY` | ключ для разработки | ключ подписи JWT, в продакшене обязательно поменять |
| `RUSTFS_ACCESS_KEY`, `RUSTFS_SECRET_KEY` | `rustfsadmin` | доступ к RustFS |
| `RUSTFS_CONSOLE_PORT` | `9001` | порт консоли RustFS |
| `S3_BUCKET`, `S3_REGION` | `web-observer`, `us-east-1` | bucket и регион S3 |
| `YOUTUBE_API_KEY` | — | ключ YouTube Data API v3, без него плейлисты не проверяются |
| `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | `webobserver` | доступ к RabbitMQ |
| `RABBITMQ_AMQP_PORT`, `RABBITMQ_MANAGEMENT_PORT` | `5672`, `15672` | порты RabbitMQ |
| `MAILPIT_SMTP_PORT`, `MAILPIT_HTTP_PORT` | `1025`, `8025` | порты Mailpit |
| `SMTP_FROM_ADDRESS`, `SMTP_FROM_NAME` | `noreply@web-observer.local`, `WebObserver` | отправитель писем |
| `COLLECTOR_LOG_LEVEL` | `info` | уровень логов коллектора |

В compose `core-api` всегда отправляет письма в Mailpit. Для настоящей почты
поменяйте `SmtpOptions__Host`, `SmtpOptions__Port` у `core-api` в
`deploy/compose.yaml` и добавьте `SmtpOptions__UserName`,
`SmtpOptions__Password`, `SmtpOptions__UseSsl` или `SmtpOptions__UseStartTls`.

Остальные настройки коллектора описаны в его
[README](../src/collector/README.ru.md#переменные-окружения).

## Запуск отдельных сервисов

Можно поднять в Docker только инфраструктуру, а нужный сервис запускать
локально:

```sh
docker compose -f deploy/compose.yaml up -d postgres0 postgres1 postgres2 rustfs rabbitmq mailpit
```

Как запустить каждый сервис:

- [core-api](../src/core-api/README.ru.md)
- [collector](../src/collector/README.ru.md)
- [frontend](../src/frontend/README.ru.md)

## Нагрузочное тестирование

Отдельный стенд и сценарии описаны в [load-test](../load-test/README.ru.md).
