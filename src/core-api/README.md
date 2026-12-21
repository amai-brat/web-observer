**English** | [Русский](README.ru.md)

# WebObserver Core API

The API for the frontend, built with ASP.NET Core 11 and EF Core. It handles
sign up and sign in, tracked resources, observation history, database
migrations and sending notification emails.

## Structure

| Project | Contents |
|---|---|
| `WebObserver.CoreApi.Core` | entities and shared interfaces |
| `WebObserver.CoreApi.Feature` | endpoints, requests, validators (FluentValidation), scheduling |
| `WebObserver.CoreApi.Infrastructure` | EF Core and migrations, JWT and password hashing, S3, RabbitMQ and SMTP |
| `WebObserver.CoreApi.Web` | entry point, settings |
| `tests/WebObserver.CoreApi.Tests` | unit and integration tests |

There are two database contexts: `WriteDbContext` writes to the master
(`ConnectionStrings:WriteDb`), `ReadDbContext` reads from the replicas
(`ConnectionStrings:ReadDb`).

## Running

You need PostgreSQL, RustFS, RabbitMQ and Mailpit. The easiest way is to start
them from the shared compose file (from the repository root):

```sh
docker compose -f deploy/compose.yaml up -d postgres0 postgres1 postgres2 rustfs rabbitmq mailpit
```

Then, from `src/core-api`:

```sh
dotnet run --project src/WebObserver.CoreApi.Web
```

The API listens on `http://localhost:5170`. In the `Development` environment
Swagger UI is available at <http://localhost:5170/swagger>. Migrations are
applied automatically on startup.

RustFS in compose doesn't publish the S3 port `9000`, while `appsettings.json`
points to `http://localhost:9000`. For a local `core-api` to work with files,
add `"9000:9000"` to the `rustfs` ports in compose.

Settings live in `src/WebObserver.CoreApi.Web/appsettings.json` and can be
overridden with environment variables like `SmtpOptions__Host`.

| Section | What it configures |
|---|---|
| `ConnectionStrings` | `WriteDb` (master) and `ReadDb` (replicas) |
| `JwtOptions` | issuer, audience, key and token lifetime (60 minutes) |
| `S3Options` | RustFS address, public address for links, keys, bucket |
| `RabbitMqOptions` | connection, exchange, queue, retry count |
| `SmtpOptions` | SMTP server, SSL/STARTTLS, credentials, sender |

## API

All paths start with `/api/v1`. Apart from sign up and sign in, requests need an
`Authorization: Bearer <token>` header.

| Method and path | What it does |
|---|---|
| `POST /auth/signup` | sign up |
| `POST /auth/signin` | sign in, returns a JWT |
| `GET /templates` | templates with their triggers |
| `GET /tracked-resources` | the user's resources |
| `POST /tracked-resources` | add a resource |
| `GET /tracked-resources/{id}` | a single resource |
| `PATCH /tracked-resources/{id}` | change the schedule |
| `DELETE /tracked-resources/{id}` | delete a resource (soft delete) |
| `GET /tracked-resources/{id}/observations` | paged observation history |
| `GET /tracked-resources/{id}/observations/{observationId}/diff` | changes in an observation |
| `GET /tracked-resources/{id}/observations/{observationId}/snapshot` | observation snapshot |

See Swagger for the full request and response formats.

## Migrations

To add a migration (requires `dotnet-ef`: `dotnet tool install --global dotnet-ef`):

```sh
dotnet ef migrations add <Name> \
  --project src/WebObserver.CoreApi.Infrastructure \
  --startup-project src/WebObserver.CoreApi.Web \
  --context WriteDbContext
```

## Tests

```sh
dotnet test
```

Integration tests start PostgreSQL with Testcontainers, so Docker has to be
running.
