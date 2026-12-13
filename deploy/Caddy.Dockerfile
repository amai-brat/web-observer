FROM node:24-alpine AS frontend
WORKDIR /app

RUN npm install --global pnpm@12.28.0
COPY src/frontend/package.json src/frontend/pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile

COPY src/frontend/ ./
# Пустой base URL означает запросы к API на том же origin (через Caddy).
ARG VITE_API_BASE_URL
ENV VITE_API_BASE_URL=${VITE_API_BASE_URL}
RUN pnpm build

FROM caddy:2-alpine

COPY deploy/Caddyfile /etc/caddy/Caddyfile
COPY --from=frontend /app/dist /srv
