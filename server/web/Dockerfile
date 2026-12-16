FROM public.ecr.aws/docker/library/node:26.13.0-alpine3.23@sha256:44a3247313f9bc069a4ec25d01b66254ed7dc4d0408727d8720dc827f0753423 AS build

WORKDIR /src/server/web
RUN npm install --global pnpm@12.11.2
COPY server/web/package.json server/web/pnpm-lock.yaml server/web/pnpm-workspace.yaml ./
COPY server/docs/openapi.json /src/server/docs/openapi.json
RUN pnpm install --frozen-lockfile
COPY server/web/ ./
RUN pnpm run generate:api && pnpm run build

FROM --platform=$BUILDPLATFORM public.ecr.aws/docker/library/golang:1.27.5-alpine3.25@sha256:5f45016684b61f62471a0fb44e9f5db16a4583df2cd2897c8e601123415c124d AS caddy-build

ARG TARGETARCH
RUN apk add --no-cache ca-certificates
WORKDIR /src/caddy
COPY server/web/caddy/go.mod server/web/caddy/go.sum ./
RUN go mod download
COPY server/web/caddy/main.go ./main.go
COPY server/deploy/Caddyfile ./Caddyfile
RUN mkdir -p /out/runtime/data /out/runtime/config \
    && touch /out/runtime/data/.volume-root /out/runtime/config/.volume-root \
    && cp "$(go env GOMODCACHE)/github.com/caddyserver/caddy/v2@v2.11.9/LICENSE" /out/Caddy-LICENSE \
    && CGO_ENABLED=0 GOOS=linux GOARCH=${TARGETARCH} go build -trimpath -buildvcs=false -ldflags='-s -w' -o /out/caddy . \
    && /out/caddy validate --config ./Caddyfile --adapter caddyfile

FROM scratch

ENV XDG_CONFIG_HOME=/config \
    XDG_DATA_HOME=/data

COPY --from=caddy-build --chown=10001:10001 /out/caddy /usr/bin/caddy
COPY --from=caddy-build --chown=10001:10001 /out/runtime/data/ /data/
COPY --from=caddy-build --chown=10001:10001 /out/runtime/config/ /config/
COPY --from=caddy-build --chown=10001:10001 /etc/ssl/certs/ca-certificates.crt /etc/ssl/certs/ca-certificates.crt
COPY --from=caddy-build --chown=10001:10001 /out/Caddy-LICENSE /licenses/Caddy-LICENSE
COPY --chown=10001:10001 server/deploy/Caddyfile /etc/caddy/Caddyfile
COPY --from=build --chown=10001:10001 /src/server/web/dist/ /srv/
USER 10001:10001
EXPOSE 8080 8081
CMD ["caddy", "run", "--config", "/etc/caddy/Caddyfile", "--adapter", "caddyfile"]
