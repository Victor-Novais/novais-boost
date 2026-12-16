FROM public.ecr.aws/docker/library/alpine:3.24@sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf

RUN apk upgrade --no-cache \
    && apk add --no-cache age ca-certificates jq postgresql17-client rclone \
    && addgroup -g 10001 -S novais \
    && adduser -u 10001 -S -D -G novais novais \
    && mkdir -p /backups /run/rclone /rclone /test-keys \
    && chown -R novais:novais /backups /rclone /test-keys

COPY server/deploy/backup/backup.sh /usr/local/bin/backup.sh
COPY server/deploy/backup/restore.sh /usr/local/bin/restore.sh
COPY server/deploy/backup/entrypoint.sh /usr/local/bin/entrypoint.sh
RUN chmod 0555 /usr/local/bin/backup.sh /usr/local/bin/restore.sh /usr/local/bin/entrypoint.sh
WORKDIR /backups
USER 10001:10001
ENTRYPOINT ["/usr/local/bin/entrypoint.sh"]
CMD ["backup"]
