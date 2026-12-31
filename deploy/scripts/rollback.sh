#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
source "$root/scripts/lib.sh"
[[ $# == 1 && "$1" == --approved-compatible ]] || { echo 'Usage: rollback.sh --approved-compatible (confirm schema compatibility)' >&2; exit 2; }
domain=$(read_domain "$root/.env")
exec 9>"$root/state/deploy.lock"
flock -n 9 || { echo 'Another deployment or rollback is running.' >&2; exit 1; }
current="$root/state/current.env"
previous="$root/state/previous.env"
validate_release "$current" && validate_release "$previous" || { echo 'No valid rollback pair.' >&2; exit 1; }
unset FITLOG_SHA FITLOG_IMAGE FITLOG_MIGRATION_IMAGE
compose() {
    local manifest="$1"; shift
    docker compose --project-directory "$root" --env-file "$root/.env" --env-file "$manifest" -f "$root/compose.production.yaml" "$@"
}
if compose "$previous" pull api && compose "$previous" up -d --wait --wait-timeout 120 --no-deps api && smoke_test "$domain"; then
    # Keep the old current for a potential roll-forward.
    cp -- "$current" "$root/state/rollforward.env"
    cp -- "$previous" "$current.tmp"
    mv -- "$current.tmp" "$current"
    rm -- "$previous"
    echo 'Application rollback succeeded; database schema unchanged.'
else
    echo 'Rollback failed; attempting to restore current application.' >&2
    compose "$current" up -d --wait --wait-timeout 120 --no-deps api && smoke_test "$domain" || echo 'Manual recovery required.' >&2
    exit 1
fi
