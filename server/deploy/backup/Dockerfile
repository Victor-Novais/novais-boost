FROM alpine:3.24@sha256:f59abe656b692d901e184be3445e084786602108599d2a51d229c0f5a48c71bf

RUN addgroup -g 10001 -S novais \
    && adduser -u 10001 -S -D -G novais novais
COPY server/deploy/backup/backup.sh /usr/local/bin/backup.sh
RUN chmod 0555 /usr/local/bin/backup.sh
USER 10001:10001
ENTRYPOINT ["/usr/local/bin/backup.sh"]
