#!/bin/sh
set -eu
umask 077

backup_file=''
identity_file=${AGE_IDENTITY_FILE:-}
confirmed=false
while [ "$#" -gt 0 ]; do
    case "$1" in
        --file)
            [ "$#" -ge 2 ] || { echo "--file requires a path." >&2; exit 64; }
            backup_file=$2
            shift 2
            ;;
        --identity)
            [ "$#" -ge 2 ] || { echo "--identity requires a path." >&2; exit 64; }
            identity_file=$2
            shift 2
            ;;
        --confirm-database-replacement)
            confirmed=true
            shift
            ;;
        *)
            echo "Usage: restore --file /backups/<archive> --identity <path> --confirm-database-replacement" >&2
            exit 64
            ;;
    esac
done

: "${PGHOST:?PGHOST is required}"
: "${PGPORT:?PGPORT is required}"
: "${PGDATABASE:?PGDATABASE is required}"
: "${PGUSER:?PGUSER is required}"
: "${PGPASSWORD:?PGPASSWORD is required}"
: "${backup_file:?--file is required}"
: "${identity_file:?--identity is required}"
if [ "$confirmed" != true ]; then
    echo "Restore replaces objects in the target database; pass --confirm-database-replacement to continue." >&2
    exit 64
fi

backup_dir=${BACKUP_DIR:-/backups}
case "$backup_file" in
    "$backup_dir"/novais-*.dump.age) ;;
    *) echo "Backup file must be an encrypted NOVAIS archive in the backup directory." >&2; exit 64 ;;
esac
if [ ! -f "$backup_file" ] || [ ! -r "$backup_file" ]; then
    echo "Backup file is unavailable." >&2
    exit 66
fi
if [ ! -f "$identity_file" ] || [ ! -r "$identity_file" ]; then
    echo "Age identity file is unavailable." >&2
    exit 66
fi

dump_tmp=$(mktemp /tmp/novais-restore.XXXXXX)
cleanup() { rm -f "$dump_tmp"; }
trap cleanup EXIT HUP INT TERM

if ! age --decrypt --identity "$identity_file" --output "$dump_tmp" "$backup_file"; then
    echo "Backup decryption failed; the database was not changed." >&2
    exit 1
fi
if ! pg_restore --list "$dump_tmp" > /dev/null; then
    echo "Backup archive is invalid; the database was not changed." >&2
    exit 1
fi
if ! BACKUP_PRESERVE_FILENAME=$(basename "$backup_file") /usr/local/bin/backup.sh; then
    echo "Pre-restore backup failed; the database was not changed." >&2
    exit 1
fi
if ! pg_restore --exit-on-error --single-transaction --clean --if-exists --no-owner --no-privileges --dbname="$PGDATABASE" "$dump_tmp"; then
    echo "Database restore failed." >&2
    exit 1
fi

echo "Database restore completed."
