[English](README.md) | **Русский**

# WebObserver Collector

Сервис-наблюдатель на Go. Он периодически опрашивает отслеживаемые ресурсы
(файлы, плейлисты YouTube, элементы по XPath — расширяемо через шаблоны) по
cron-расписанию, фиксирует изменения и сохраняет наблюдения и снапшоты в
общую с `core-api` базу PostgreSQL и S3-совместимое хранилище (RustFS).

## Архитектура

```
 [ PostgreSQL ] ──(claim: короткая транзакция SKIP LOCKED + lease)──▶ [ Claimer ]
       ▲                                                                 │
       │  Возврат результата (Commit)                                    │ chan Task (backpressure)
       ▼                                                                 ▼
 [ Persister (2-я короткая транзакция) ] ◀── Result ── [ Worker pool ] ◀── [ Dispatcher: per-host limiter ]
                                          ▲                                │
                                          └──── HTTP / YouTube / S3 ───────┘
```

Ключевые решения:

- **Lease-based lock + короткий `SELECT ... FOR UPDATE SKIP LOCKED`.** Задача
  захватывается в одной короткой транзакции (единицы мс): строки блокируются,
  проставляются `lock_id` и `locked_until`, транзакция сразу коммитится.
  Долгий сетевой I/O выполняется **вне** транзакции. Если воркер упадёт,
  лиза «протухнет» по `locked_until` и ресурс подхватит другой инстанс.
- **`next_run_at`** считается в `core-api` при создании/обновлении ресурса и
  пересчитывается коллектором после каждого наблюдения. Частичный индекс
  `ix_tracked_resources_due` выбирает только активные задачи.
- **Pull-based с backpressure.** Claimer берёт из БД ровно столько задач,
  сколько свободно воркеров (не больше `claim_batch`), поэтому очередь не
  растёт бесконечно и задачи не «протухают» в памяти.
- **Двухуровневый rate limiting.** Глобальная конкурентность ограничена
  размером пула воркеров, а на каждый хост — отдельный token bucket
  (`golang.org/x/time/rate`) + лимит одновременных запросов. Если лимитер
  требует слишком долго ждать, воркер **не блокируется**, а возвращает задачу
  в БД с новым `next_run_at` (сдвигом) — другие домены продолжают
  обрабатываться (нет head-of-line blocking).
- **Реестр шаблонов.** Каждый шаблон (`file`, `youtube_playlist`, `html_element`)
  реализует интерфейс `observer.Observer` и регистрируется по дискриминатору.
- **Потоковая обработка файлов.** Тело ответа читается через
  `io.TeeReader`+`io.LimitReader` (хэш SHA-256 и длина считаются на лету,
  без загрузки всего файла в память), а при включённом `save_to_storage`
  стримится в S3 через multipart-upload.
- **SSRF-защита.** Кастомный `net.Dialer.Control` блокирует зарезервированные
  и приватные диапазоны (loopback, RFC1918, cloud metadata и т.д.).
- **Graceful shutdown.** По SIGINT/SIGTERM claimer перестаёт брать новые
  задачи, пул дожидается уже взятых (с таймаутом), лиза продлевается
  фоновой горутиной-heartbeat.

## Запуск

Локально (нужны поднятые PostgreSQL и RustFS, см. `deploy/compose.yaml`):

```sh
go run ./cmd/collector
```

В Docker (через общий compose):

```sh
docker compose -f deploy/compose.yaml up --build collector
```

Перед запуском примените миграции `core-api`: коллектор ожидает колонки
`next_run_at`, `consecutive_failures` и nullable `file_snapshots.object_key`.
Bucket `S3_BUCKET` должен существовать заранее — коллектор не создаёт его
автоматически. Например, для локального RustFS:

```sh
AWS_ACCESS_KEY_ID='rustfsadmin' \
AWS_SECRET_ACCESS_KEY='rustfsadmin' \
aws --region us-east-1 --endpoint-url http://localhost:9000 s3 mb s3://web-observer
```

При нескольких экземплярах коллектора per-host лимиты считаются локально,
поэтому фактическая нагрузка на хост умножается на число экземпляров. Начните
с одного-двух экземпляров или уменьшите `COLLECTOR_PER_HOST_RPS`.

## Переменные окружения

Все параметры задаются через переменные окружения (см. `internal/config`):

| Переменная | По умолчанию | Описание |
|---|---|---|
| `COLLECTOR_DATABASE_URL` | `postgres://...@localhost:5440/appuser` | DSN PostgreSQL |
| `COLLECTOR_INSTANCE_ID` | `host-pid-uuid` | Идентификатор инстанса для `lock_id` |
| `COLLECTOR_WORKERS` | `8` | Размер пула воркеров (глобальная конкурентность) |
| `COLLECTOR_CLAIM_BATCH` | `32` | Максимум задач за один claim |
| `COLLECTOR_POLL_INTERVAL` | `2s` | Период опроса БД на появление задач |
| `COLLECTOR_LEASE_DURATION` | `5m` | Время жизни блокировки |
| `COLLECTOR_OBSERVATION_TIMEOUT` | `5m` | Таймаут на одно наблюдение |
| `COLLECTOR_SAVE_TIMEOUT` | `30s` | Таймаут на сохранение результата |
| `COLLECTOR_SHUTDOWN_TIMEOUT` | `30s` | Таймаут на graceful shutdown |
| `COLLECTOR_MAX_BODY_BYTES` | `512MiB` | Лимит размера тела |
| `COLLECTOR_MAX_HTML_BYTES` | `10MiB` | Лимит размера страницы для `html_element` |
| `COLLECTOR_PER_HOST_RPS` | `1` | Запросов/сек на хост |
| `COLLECTOR_PER_HOST_BURST` | `2` | Бурст на хост |
| `COLLECTOR_PER_HOST_CONCURRENCY` | `2` | Параллельных запросов на хост |
| `COLLECTOR_MAX_LIMITER_DELAY` | `2s` | Максимальное ожидание лимитера до requeue |
| `COLLECTOR_ALLOW_PRIVATE_ADDRESSES` | `false` | Отключает SSRF-защиту для приватных/loopback адресов. **Только для локальных нагрузочных тестов** (`load-test/`), не включать в production |
| `COLLECTOR_YOUTUBE_API_KEY` | — | API-ключ YouTube Data API v3 (также читается `YOUTUBE_API_KEY`) |
| `COLLECTOR_NOTIFICATIONS_ENABLED` | `true` | Публиковать события уведомлений в RabbitMQ |
| `COLLECTOR_RABBITMQ_URL` | `amqp://webobserver:webobserver@localhost:5672/` | AMQP URL RabbitMQ |
| `COLLECTOR_RABBITMQ_EXCHANGE` | `web-observer.notifications` | Exchange уведомлений |
| `COLLECTOR_RABBITMQ_QUEUE` | `web-observer.notifications.email` | Очередь уведомлений |
| `COLLECTOR_RABBITMQ_ROUTING_KEY` | `email` | Ключ маршрутизации уведомлений |
| `S3_ENDPOINT`, `S3_ACCESS_KEY`, ... | — | Параметры S3/RustFS |

## Триггеры уведомлений

После успешного сохранения наблюдения коллектор выбирает стратегию по
`templates.trigger` и публикует событие в RabbitMQ, если триггер сработал:

- `file_sha256_changed` — SHA-256 текущего файла отличается от предыдущего
  снапшота (первое наблюдение и ответ `304 Not Modified` не считаются
  изменением);
- `youtube_video_unavailable` — в диффе плейлиста есть ролики, ставшие
  недоступными (`unavailable`), то есть ролик был доступен в прошлом снапшоте
  и стал `private`/`privacyStatusUnspecified`;
- `html_element_value_changed` — в диффе элемента изменился `textContent` с
  учётом нормализации пробелов (включая появление или исчезновение элемента).
  Изменение только атрибутов/разметки без изменения текста триггер не вызывает.

Событие содержит данные получателя, шаблона, ресурса и подробности изменения.
`core-api` читает очередь и отправляет письмо по SMTP.

## Плейлисты YouTube

Шаблон `youtube_playlist` использует официальный клиент YouTube Data API v3
(`google.golang.org/api/youtube/v3`) и требует `COLLECTOR_YOUTUBE_API_KEY`.
Наблюдатель получает все страницы плейлиста (`PlaylistItems.list`) и сохраняет
текущее состояние каждого ролика. Состояния роликов (`video_states`) не
привязаны к пользователю: если ролик стал недоступным, его сохранённый вариант
доступен всем плейлистам, в которых встречается тот же `videoId`.

Недоступными считаются статусы `private` и `privacyStatusUnspecified`.
Шаблон не поддерживает сохранение содержимого в S3.

## Элементы HTML

Шаблон `html_element` загружает страницу, находит элемент по XPath и сохраняет
его `innerHTML`, `outerHTML` и `textContent` в PostgreSQL.

- JavaScript не выполняется: элементы, которые страница создаёт скриптами,
  найдены не будут.
- Если выражению соответствует несколько элементов, берётся первый.
- Если элемент не найден, наблюдение всё равно сохраняется (`found = false`).
  Ответы с кодом ошибки считаются неудачным наблюдением, как и для файлов.
- Изменением считается любое отличие `outerHTML`. Признак `textChanged`
  показывает, изменился ли текст без учёта пробельных символов.
- `outerHTML` элемента не может быть больше 1 МиБ.

## Тесты

Модульные тесты не требуют внешних зависимостей:

```sh
go test ./...
```

Интеграционные тесты хранилища (`internal/store`) проверяют claim/lease/
persist-логику против реального PostgreSQL. Они пропускаются без переменной:

```sh
COLLECTOR_INTEGRATION=1 go test ./internal/store/...
```

Тесты используют локальную dev-базу из `deploy/compose.yaml` и сид-данные
(пользователя и шаблон), поэтому запускайте их только на dev-базе. На время
теста чужие просроченные ресурсы могут получить лизи `instance-1`; она
истечёт через минуту.
