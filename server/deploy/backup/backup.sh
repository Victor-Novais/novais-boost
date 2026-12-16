#!/bin/sh
set -eu
umask 077

if [ "$#" -ne 0 ]; then
    echo "Backup accepts no arguments." >&2
    exit 64
fi

: "${PGHOST:?PGHOST is required}"
: "${PGPORT:?PGPORT is required}"
: "${PGDATABASE:?PGDATABASE is required}"
: "${PGUSER:?PGUSER is required}"
: "${PGPASSWORD:?PGPASSWORD is required}"
: "${AGE_RECIPIENT:?AGE_RECIPIENT is required}"

case "$AGE_RECIPIENT" in
    age1*) ;;
    *) echo "AGE_RECIPIENT must be an age public recipient." >&2; exit 64 ;;
esac

backup_dir=${BACKUP_DIR:-/backups}
mkdir -p "$backup_dir"
if [ ! -w "$backup_dir" ]; then
    echo "Backup directory is not writable." >&2
    exit 73
fi

dump_tmp=$(mktemp /tmp/novais-db.XXXXXX)
archive_tmp=$(mktemp "$backup_dir/.novais-encrypted.XXXXXX")
remote_listing=$(mktemp /tmp/novais-remote-list.XXXXXX)
remote_names=$(mktemp /tmp/novais-remote-names.XXXXXX)
local_names=$(mktemp /tmp/novais-local-names.XXXXXX)
nonce_tmp=$(mktemp /tmp/novais-id.XXXXXX)
cleanup() {
    rm -f "$dump_tmp" "$archive_tmp" "$remote_listing" "$remote_names" "$local_names" "$nonce_tmp"
}
trap cleanup EXIT HUP INT TERM

if ! pg_dump --format=custom --no-owner --no-acl --compress=6 --file="$dump_tmp"; then
    echo "PostgreSQL dump failed." >&2
    exit 1
fi
if [ ! -s "$dump_tmp" ]; then
    echo "PostgreSQL dump is empty." >&2
    exit 1
fi

epoch=$(date -u '+%s')
timestamp=$(date -u '+%Y%m%dT%H%M%SZ')
nonce=${nonce_tmp##*.}
filename="novais-${epoch}-${timestamp}-${nonce}.dump.age"
archive_path="$backup_dir/$filename"
if [ -e "$archive_path" ]; then
    echo "Backup name collision; refusing to replace an existing archive." >&2
    exit 1
fi
if ! age --encrypt --recipient "$AGE_RECIPIENT" --output "$archive_tmp" "$dump_tmp"; then
    echo "Backup encryption failed." >&2
    exit 1
fi
if [ ! -s "$archive_tmp" ]; then
    echo "Encrypted backup is empty." >&2
    exit 1
fi
chmod 0600 "$archive_tmp"
mv "$archive_tmp" "$archive_path"

remote=${RCLONE_REMOTE:-}
if [ -n "$remote" ]; then
    set --
    if [ -n "${RCLONE_CONFIG:-}" ]; then
        set -- --config "$RCLONE_CONFIG"
    fi
    remote_dir=${remote%/}
    if ! rclone "$@" mkdir "$remote_dir"; then
        echo "Remote backup destination is unavailable." >&2
        exit 1
    fi
    if ! rclone "$@" copyto "$archive_path" "$remote_dir/$filename"; then
        echo "Remote backup upload failed." >&2
        exit 1
    fi
    if ! rclone "$@" lsjson --files-only --include 'novais-*.dump.age' "$remote_dir" > "$remote_listing"; then
        echo "Remote backup listing failed." >&2
        exit 1
    fi
    if ! jq -r --arg preserve "${BACKUP_PRESERVE_FILENAME:-}" '
        sort_by(.Name) | reverse
        | if $preserve == "" then .[30:] | .[].Name
          else (map(select(.Name == $preserve)) | length) as $count
            | map(select(.Name != $preserve)) | .[(30 - $count):] | .[].Name
          end
    ' "$remote_listing" > "$remote_names"; then
        echo "Remote backup listing could not be read." >&2
        exit 1
    fi
    while IFS= read -r old_name; do
        [ -n "$old_name" ] || continue
        case "$old_name" in
            novais-*.dump.age) ;;
            *) echo "Remote backup listing contained an invalid name." >&2; exit 1 ;;
        esac
        if ! rclone "$@" deletefile "$remote_dir/$old_name"; then
            echo "Remote backup retention failed." >&2
            exit 1
        fi
    done < "$remote_names"
fi

for archive in "$backup_dir"/novais-*.dump.age; do
    [ -f "$archive" ] || continue
    basename "$archive"
done | LC_ALL=C sort -r > "$local_names"

index=0
local_limit=30
if [ -n "${BACKUP_PRESERVE_FILENAME:-}" ] && [ -f "$backup_dir/$BACKUP_PRESERVE_FILENAME" ]; then
    local_limit=29
fi
while IFS= read -r old_name; do
    [ -n "$old_name" ] || continue
    if [ "$old_name" = "${BACKUP_PRESERVE_FILENAME:-}" ]; then
        continue
    fi
    index=$((index + 1))
    if [ "$index" -gt "$local_limit" ]; then
        case "$old_name" in
            novais-*.dump.age) rm -f "$backup_dir/$old_name" ;;
            *) echo "Local backup listing contained an invalid name." >&2; exit 1 ;;
        esac
    fi
done < "$local_names"

echo "Backup created: $archive_path"
