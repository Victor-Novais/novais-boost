FROM node:26.13.0-alpine3.23@sha256:44a3247313f9bc069a4ec25d01b66254ed7dc4d0408727d8720dc827f0753423 AS build

WORKDIR /src/server/web
RUN npm install --global pnpm@12.11.2
COPY server/web/package.json server/web/pnpm-lock.yaml server/web/pnpm-workspace.yaml ./
COPY server/docs/openapi.json /src/server/docs/openapi.json
RUN pnpm install --frozen-lockfile
COPY server/web/ ./
RUN pnpm run generate:api && pnpm run build

FROM caddy:2.11.9-alpine@sha256:003a97808e781aa9f7e75cc2f43d34d461099031faf5e20faefb9f61126836f0

COPY server/deploy/Caddyfile /etc/caddy/Caddyfile
COPY --from=build /src/server/web/dist/ /srv/
RUN addgroup -g 10001 -S caddy \
    && adduser -u 10001 -S -D -G caddy caddy \
    && mkdir -p /data /config /srv \
    && chown -R caddy:caddy /data /config /srv
RUN caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
USER caddy
EXPOSE 8080
CMD ["caddy", "run", "--config", "/etc/caddy/Caddyfile", "--adapter", "caddyfile"]
