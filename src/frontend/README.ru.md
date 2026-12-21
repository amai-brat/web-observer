[English](README.md) | **Русский**

# WebObserver Frontend

Интерфейс WebObserver: React 19, TypeScript, Vite, Tailwind CSS. Данные с
сервера загружаются через TanStack Query и axios, состояние (вход, язык, тема)
хранится в zustand, переводы сделаны на i18next.

## Структура

Код в `src` разложен по слоям:

| Папка | Что внутри |
|---|---|
| `app` | роутер, провайдеры (react-query, тема), общий layout |
| `pages` | страницы: `main`, `signin`, `signup`, `home` (список ресурсов), `tracked-resource` (страница ресурса) |
| `widgets` | шапка сайта |
| `features` | вход и регистрация: запросы и хранилище токена |
| `entities` | запросы и типы для ресурсов, наблюдений и шаблонов |
| `shared` | axios-клиент, настройки, переводы (`shared/i18n/index.ts`) |

Маршруты: `/`, `/signin`, `/signup`, `/home`, `/tracked-resource/:id`.
Страницы `/home` и `/tracked-resource/:id` доступны только после входа.

## Запуск

Нужны Node.js 24 и pnpm.

```sh
pnpm install
pnpm dev
```

Dev-сервер откроется на `http://localhost:5173`. Адрес API задаётся
переменной `VITE_API_BASE_URL`, по умолчанию `http://localhost:5170`
(`core-api`, запущенный через `dotnet run`).

В `core-api` сейчас нет настройки CORS, поэтому запросы с `localhost:5173` на
другой адрес браузер заблокирует. Пока фронтенд удобнее проверять через общий
compose, где Caddy отдаёт его с того же адреса, что и API:

```sh
docker compose -f deploy/compose.yaml up --build
```

## Команды

| Команда | Что делает |
|---|---|
| `pnpm dev` | dev-сервер с горячей перезагрузкой |
| `pnpm build` | проверка типов и сборка в `dist` |
| `pnpm lint` | ESLint |
| `pnpm preview` | просмотр собранной версии |

В Docker фронтенд собирается в образ Caddy, см.
[`deploy/Caddy.Dockerfile`](../../deploy/Caddy.Dockerfile). Пустой
`VITE_API_BASE_URL` при сборке означает, что запросы идут на тот же адрес, с
которого открыт сайт.
