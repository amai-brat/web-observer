[English](architecture.md) | **Русский**

# Архитектура

## Сервисы

```mermaid
flowchart LR
    browser[Браузер] --> caddy[Caddy]
    caddy -->|/| front[frontend<br/>статика]
    caddy -->|/api/*| api[core-api]
    caddy -->|/web-observer/*| s3[(RustFS / S3)]
    api -->|запись| pg0[(postgres0<br/>мастер)]
    api -->|чтение| pg12[(postgres1, postgres2<br/>реплики)]
    pg0 -. потоковая репликация .-> pg12
    api --> s3
    collector[collector] --> pg0
    collector --> s3
    collector --> sites[Сайты, YouTube API]
    collector -->|события| mq[RabbitMQ]
    mq --> api
    api -->|SMTP| mail[Mailpit / SMTP]
```

| Сервис | Что делает |
|---|---|
| `frontend` | React + TypeScript + Vite. Собирается в статику и раздаётся через Caddy |
| `core-api` | ASP.NET Core + EF Core. API для фронтенда, миграции БД, отправка писем |
| `collector` | Сервис на Go. Проверяет ресурсы по расписанию и сохраняет результаты |
| PostgreSQL | Мастер `postgres0` и две read-only реплики `postgres1`, `postgres2` |
| RustFS | S3-совместимое хранилище для сохранённых файлов |
| RabbitMQ | Очередь событий уведомлений от `collector` к `core-api` |
| Mailpit | Локальный SMTP-сервер с веб-интерфейсом для просмотра писем |
| Caddy | Единственная внешняя точка входа и HTTPS |

## Как проходит проверка ресурса

1. Пользователь добавляет ресурс. `core-api` сохраняет его в `tracked_resources`
   и считает время следующей проверки `next_run_at` по cron-выражению.
2. `collector` раз в пару секунд забирает из базы ресурсы, у которых подошло
   время. Захват идёт короткой транзакцией с `SELECT ... FOR UPDATE SKIP LOCKED`:
   на ресурс ставится аренда (`lock_id`, `locked_until`), и транзакция сразу
   закрывается. Поэтому несколько экземпляров коллектора не возьмут один и тот же
   ресурс, а сетевые запросы не держат транзакцию открытой.
3. Воркер скачивает файл, плейлист или страницу. Число одновременных запросов к
   одному хосту ограничено, чтобы не нагружать чужие сайты.
4. Результат сохраняется второй короткой транзакцией: наблюдение
   (`observations`), снимок и, если есть изменения, дифф (`diffs`). Содержимое
   файлов при включённом сохранении уходит в RustFS. Затем пересчитывается
   `next_run_at`.
5. Если проверка не удалась, коллектор откладывает следующую попытку с
   экспоненциальной задержкой.
6. После успешного сохранения коллектор проверяет триггер шаблона и при
   срабатывании отправляет событие в RabbitMQ.

Подробнее — в [README коллектора](../src/collector/README.ru.md).

## Шаблоны

Шаблон определяет, что именно отслеживается. Все ресурсы лежат в одной таблице
`tracked_resources` и различаются колонкой `discriminator` (наследование TPH в
EF Core). Снимки у каждого шаблона свои.

| Шаблон | `discriminator` | Что сохраняется | Триггер письма |
|---|---|---|---|
| Файл в интернете | `file` | SHA-256, размер, ETag, файл в S3 (по желанию) — `file_snapshots` | `file_sha256_changed`: изменился SHA-256 |
| Плейлист YouTube | `youtube_playlist` | список роликов и их состояние — `playlist_snapshots`, `playlist_snapshot_videos`, `video_states` | `youtube_video_unavailable`: ролик стал недоступен |
| Элемент HTML | `html_element` | `textContent`, `innerHTML`, `outerHTML` первого найденного по XPath элемента — `html_element_snapshots` | `html_element_value_changed`: изменился текст, элемент появился или пропал |

Список шаблонов вместе с триггерами отдаёт `GET /api/v1/templates`.

## База данных и реплики

`core-api` пишет в мастер (`ConnectionStrings:WriteDb`), а читает с реплик
(`ConnectionStrings:ReadDb` с `Target Session Attributes=prefer-standby` и
`Load Balance Hosts=true`). Если реплики недоступны, чтение уходит на мастер.
`collector` работает только с мастером.

Реплики получают изменения через асинхронную потоковую репликацию (WAL).
Мастер создаёт пользователя для репликации в
[`deploy/init-primary.sh`](../deploy/init-primary.sh), реплики при первом
запуске клонируются с мастера через `pg_basebackup` в
[`deploy/init-standby.sh`](../deploy/init-standby.sh). Поскольку репликация
асинхронная, только что записанные данные могут появиться на реплике с
небольшой задержкой.

Миграции EF Core хранятся в `core-api` и применяются при его запуске.

## Уведомления

```mermaid
sequenceDiagram
    participant C as collector
    participant Q as RabbitMQ
    participant A as core-api
    participant S as SMTP (Mailpit)
    C->>C: сохранить наблюдение, проверить триггер
    C->>Q: событие (exchange web-observer.notifications, ключ email)
    Q->>A: очередь web-observer.notifications.email
    A->>S: письмо через MailKit
    A->>Q: ack
```

- Очередь durable, `collector` публикует с подтверждением от брокера.
- `core-api` подтверждает сообщение только после отправки письма. Если SMTP
  недоступен, сообщение публикуется заново с задержкой 5 секунд, максимум
  5 повторов.
- Письмо уходит на email владельца ресурса. Тема письма:
  `[WebObserver] <шаблон>: <триггер>`.

## Безопасность

- Вход по JWT, токен живёт 60 минут. Пароли хранятся в виде хеша PBKDF2 с солью.
- Каждый пользователь видит только свои ресурсы.
- Коллектор не ходит на приватные и служебные адреса (localhost, локальные
  сети, адреса метаданных облаков), чтобы через него нельзя было обратиться к
  внутренним сервисам (защита от SSRF).
- Ссылки на файлы в S3 выдаются как presigned URL с ограниченным сроком
  действия.
