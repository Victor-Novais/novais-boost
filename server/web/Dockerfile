FROM caddy:2.11.9-alpine@sha256:003a97808e781aa9f7e75cc2f43d34d461099031faf5e20faefb9f61126836f0

COPY server/deploy/Caddyfile /etc/caddy/Caddyfile
COPY server/web/index.html /srv/index.html
RUN addgroup -g 10001 -S caddy \
    && adduser -u 10001 -S -D -G caddy caddy \
    && mkdir -p /data /config /srv \
    && chown -R caddy:caddy /data /config /srv
RUN caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
USER caddy
EXPOSE 8080
CMD ["caddy", "run", "--config", "/etc/caddy/Caddyfile", "--adapter", "caddyfile"]
