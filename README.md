# WebObserver

Приложение, которое отслеживает веб-ресурсы по заданным шаблонам: фиксирует
изменения содержимого (файла по URL, плейлиста YouTube, элемента HTML) и
сохраняет наблюдения и снапшоты.

## Стек

- **frontend** — пользовательский интерфейс.
- **core-api** — ASP.NET Core + EF Core. Отвечает за API для фронтенда и за
  миграции базы данных.
- **collector** — сервис-наблюдатель на Go. Выбирает по cron-расписанию
  отслеживаемые ресурсы, выполняет наблюдения и сохраняет результаты.
  Подробнее — в [`src/collector/README.md`](src/collector/README.md).
- **PostgreSQL** — общая база для `core-api` и `collector`.
- **RustFS (S3)** — хранилище содержимого снапшотов.
- **RabbitMQ** — очередь событий уведомлений от `collector` к `core-api`.
- **Mailpit** — локальный SMTP-сервер и веб-интерфейс для проверки писем.

## Запуск

Инфраструктура (PostgreSQL: мастер + две read-only реплики, RustFS,
Caddy, `core-api`, collector) поднимается через
[`deploy/compose.yaml`](deploy/compose.yaml):

```sh
docker compose -f deploy/compose.yaml up --build
```

Мастер `postgres0` доступен на порту `5440`, реплики `postgres1`/`postgres2` —
на `5441`/`5442`. `core-api` читает данные с реплик через
`ConnectionStrings:ReadDb`, запись идёт на мастер (`WriteDb`).

Caddy слушает `80`/`443` и является единственной публичной точкой входа:

- `https://localhost/` — собранный frontend;
- `https://localhost/api/*` — `core-api`;
- `https://localhost/{bucket}/*` — S3 API RustFS (path-style, по умолчанию
  `/web-observer/*`);
- консоль RustFS — `http://localhost:9001`;
- RabbitMQ AMQP — `localhost:5672`, management UI — `http://localhost:15672`;
- Mailpit SMTP — `localhost:1025`, веб-интерфейс — `http://localhost:8025`.

## Уведомления по email

У каждого шаблона есть триггер, при срабатывании которого пользователь получает
письмо:

- `file` (`file_sha256_changed`) — изменился SHA-256 файла;
- `youtube_playlist` (`youtube_video_unavailable`) — ролик плейлиста стал
  недоступен;
- `html_element` (`html_element_value_changed`) — изменилось значение элемента
  (текст; появление/исчезновение элемента также считается изменением).

`collector` проверяет триггер после успешного сохранения наблюдения и публикует
событие в durable-очередь RabbitMQ `web-observer.notifications.email` (exchange
`web-observer.notifications`, routing key `email`). `core-api` читает очередь,
формирует письмо и отправляет его через SMTP. В локальном compose письма
попадают в Mailpit. Коды и описания триггеров хранятся в таблице `templates` и
доступны в `GET /api/v1/templates`.

Для файлов недостаточно изменившегося ETag или размера: письмо отправляется
только при изменении `sha256Sum`. Для HTML-элемента изменение только разметки
без изменения текста письмо не вызывает.

Для локального имени `localhost` Caddy использует свой внутренний CA, поэтому
сертификат нужно один раз принять в браузере. Для реального домена задайте
`APP_HOST` — Caddy автоматически получит сертификат Let's Encrypt.

`core-api` ходит в RustFS по внутреннему адресу (`S3Options:ServiceUrl`,
`http://rustfs:9000`), а в presigned URL подставляет публичный
(`S3Options:PublicServiceUrl`, `https://${APP_HOST}`). Caddy не меняет путь
`/{bucket}/{key}`, поэтому подпись SigV4 остаётся валидной.
