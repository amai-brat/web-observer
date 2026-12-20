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
- консоль RustFS — `http://localhost:9001`.

Для локального имени `localhost` Caddy использует свой внутренний CA, поэтому
сертификат нужно один раз принять в браузере. Для реального домена задайте
`APP_HOST` — Caddy автоматически получит сертификат Let's Encrypt.

`core-api` ходит в RustFS по внутреннему адресу (`S3Options:ServiceUrl`,
`http://rustfs:9000`), а в presigned URL подставляет публичный
(`S3Options:PublicServiceUrl`, `https://${APP_HOST}`). Caddy не меняет путь
`/{bucket}/{key}`, поэтому подпись SigV4 остаётся валидной.
