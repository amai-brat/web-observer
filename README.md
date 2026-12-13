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

Инфраструктура (PostgreSQL + RustFS + collector) поднимается через
[`deploy/compose.yaml`](deploy/compose.yaml):

```sh
docker compose -f deploy/compose.yaml up --build
```
