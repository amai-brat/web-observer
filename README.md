# WebObserver

Приложение, которое отслеживает веб-ресурсы по заданным шаблонам: фиксирует
изменения содержимого (например, файла по URL или плейлиста YouTube) и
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
collector) поднимается через [`deploy/compose.yaml`](deploy/compose.yaml):

```sh
docker compose -f deploy/compose.yaml up --build
```

Мастер `postgres0` доступен на порту `5440`, реплики `postgres1`/`postgres2` —
на `5441`/`5442`. `core-api` читает данные с реплик через
`ConnectionStrings:ReadDb`, запись идёт на мастер (`WriteDb`).
