#!/bin/sh
set -eu

mode=${1:-backup}
if [ "$#" -gt 0 ]; then
    shift
fi

case "$mode" in
    backup)
        exec /usr/local/bin/backup.sh "$@"
        ;;
    restore)
        exec /usr/local/bin/restore.sh "$@"
        ;;
    *)
        echo "Usage: backup [backup] | restore --file /backups/<archive> --identity <path> --confirm-database-replacement" >&2
        exit 64
        ;;
esac
