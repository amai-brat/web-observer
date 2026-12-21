[English](README.md) | **Русский**

# WebObserver Core API

API для фронтенда на ASP.NET Core 11 и EF Core. Отвечает за регистрацию и вход,
отслеживаемые ресурсы, историю наблюдений, миграции базы данных и отправку
писем-уведомлений.

## Структура

| Проект | Что внутри |
|---|---|
| `WebObserver.CoreApi.Core` | сущности и общие интерфейсы |
| `WebObserver.CoreApi.Feature` | эндпоинты, запросы, валидаторы (FluentValidation), расписание |
| `WebObserver.CoreApi.Infrastructure` | EF Core и миграции, JWT и хеширование паролей, S3, RabbitMQ и SMTP |
| `WebObserver.CoreApi.Web` | точка входа, настройки |
| `tests/WebObserver.CoreApi.Tests` | модульные и интеграционные тесты |

Для базы есть два контекста: `WriteDbContext` пишет в мастер
(`ConnectionStrings:WriteDb`), `ReadDbContext` читает с реплик
(`ConnectionStrings:ReadDb`).

## Запуск

Нужны PostgreSQL, RustFS, RabbitMQ и Mailpit. Проще всего поднять их из
общего compose (из корня репозитория):

```sh
docker compose -f deploy/compose.yaml up -d postgres0 postgres1 postgres2 rustfs rabbitmq mailpit
```

Затем из папки `src/core-api`:

```sh
dotnet run --project src/WebObserver.CoreApi.Web
```

API слушает `http://localhost:5170`. В окружении `Development` доступен
Swagger UI: <http://localhost:5170/swagger>. Миграции применяются
автоматически при запуске.

RustFS в compose не публикует S3-порт `9000` наружу, а в `appsettings.json`
указан `http://localhost:9000`. Чтобы локальный `core-api` работал с файлами,
добавьте сервису `rustfs` в compose порт `"9000:9000"`.

Настройки лежат в `src/WebObserver.CoreApi.Web/appsettings.json`, их можно
переопределить переменными окружения вида `SmtpOptions__Host`.

| Секция | Что настраивает |
|---|---|
| `ConnectionStrings` | `WriteDb` (мастер) и `ReadDb` (реплики) |
| `JwtOptions` | издатель, аудитория, ключ и время жизни токена (60 минут) |
| `S3Options` | адрес RustFS, публичный адрес для ссылок, ключи, bucket |
| `RabbitMqOptions` | подключение, exchange, очередь, число повторов |
| `SmtpOptions` | SMTP-сервер, SSL/STARTTLS, логин, отправитель |

## API

Все пути начинаются с `/api/v1`. Кроме входа и регистрации, запросы требуют
заголовок `Authorization: Bearer <token>`.

| Метод и путь | Что делает |
|---|---|
| `POST /auth/signup` | регистрация |
| `POST /auth/signin` | вход, возвращает JWT |
| `GET /templates` | шаблоны с триггерами |
| `GET /tracked-resources` | ресурсы пользователя |
| `POST /tracked-resources` | добавить ресурс |
| `GET /tracked-resources/{id}` | один ресурс |
| `PATCH /tracked-resources/{id}` | изменить расписание |
| `DELETE /tracked-resources/{id}` | удалить ресурс (мягкое удаление) |
| `GET /tracked-resources/{id}/observations` | история наблюдений с пагинацией |
| `GET /tracked-resources/{id}/observations/{observationId}/diff` | изменения в наблюдении |
| `GET /tracked-resources/{id}/observations/{observationId}/snapshot` | снимок наблюдения |

Подробное описание запросов и ответов — в Swagger.

## Миграции

Новая миграция (нужен `dotnet-ef`: `dotnet tool install --global dotnet-ef`):

```sh
dotnet ef migrations add <Name> \
  --project src/WebObserver.CoreApi.Infrastructure \
  --startup-project src/WebObserver.CoreApi.Web \
  --context WriteDbContext
```

## Тесты

```sh
dotnet test
```

Интеграционные тесты поднимают PostgreSQL через Testcontainers, поэтому нужен
запущенный Docker.
