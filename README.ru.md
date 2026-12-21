[English](README.md) | **Русский**

# WebObserver

Сервис, который следит за веб-ресурсами по расписанию и присылает письмо, когда
в них что-то меняется. Вся история проверок сохраняется, любое изменение можно
открыть и посмотреть.

![Мои отслеживания](docs/images/ru/home.png)

## Возможности

- Три шаблона отслеживания:
  - **файл в интернете** — изменения содержимого по SHA-256, копии версий в
    S3-хранилище;
  - **плейлист YouTube** — добавленные, удалённые и ставшие недоступными
    ролики, сохранённые сведения о них, поиск в Web Archive;
  - **элемент HTML** — значение элемента страницы по XPath, например цена
    товара или курс валюты.
- Расписание проверок по cron: каждый день, неделю или месяц.
- История наблюдений, снимки и сравнение с предыдущей проверкой.
- Уведомления на почту по триггеру шаблона.
- Интерфейс на русском и английском, светлая и тёмная тема.

## Стек

- **frontend** — React, TypeScript, Vite, Tailwind CSS.
- **core-api** — ASP.NET Core, EF Core, PostgreSQL.
- **collector** — Go.
- **PostgreSQL** — мастер и две read-only реплики.
- **RustFS** — S3-совместимое хранилище.
- **RabbitMQ** — события уведомлений от `collector` к `core-api`.
- **Mailpit** — локальный SMTP-сервер для проверки писем.
- **Caddy** — точка входа и HTTPS.

## Быстрый старт

```sh
docker compose -f deploy/compose.yaml up --build
```

Сайт откроется на <https://localhost/>, письма видно в Mailpit на
<http://localhost:8025>. Перед первым запуском прочитайте
[docs/deployment.ru.md](docs/deployment.ru.md): там про bucket в RustFS,
настройки и адреса остальных сервисов.

## Документация

- [Руководство пользователя](docs/user-guide.ru.md)
- [Архитектура](docs/architecture.ru.md)
- [Запуск](docs/deployment.ru.md)
- Сервисы: [core-api](src/core-api/README.ru.md),
  [collector](src/collector/README.ru.md),
  [frontend](src/frontend/README.ru.md),
  [load-test](load-test/README.ru.md)

## Лицензия

[AGPL-3.0](LICENSE)
