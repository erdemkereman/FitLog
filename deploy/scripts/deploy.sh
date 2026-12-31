#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
source "$root/scripts/lib.sh"
[[ $# == 2 && "$2" == --approved-compatible ]] || {
    echo "Usage: $0 <release.env|--stdin> --approved-compatible" >&2
    echo 'Confirm backup/restore, reviewed migration SQL and compatibility with the previous application before running.' >&2
    exit 2
}
[[ -f "$root/.env" && -f "$root/migration.env" ]] || {
    echo 'Missing private .env or migration.env.' >&2; exit 1;
}
domain=$(read_domain "$root/.env")
if ! grep -Eq '^FITLOG_MIGRATION_CONNECTION_STRING=.+' "$root/migration.env" || grep -q 'REPLACE_ME' "$root/migration.env"; then
    echo 'Configure migration connection first.' >&2; exit 1
fi
mkdir -p "$root/state"
exec 9>"$root/state/deploy.lock"
flock -n 9 || { echo 'Another deployment or rollback is running.' >&2; exit 1; }
candidate=$(mktemp "$root/state/candidate.XXXXXX")
trap 'rm -f -- "$candidate"' EXIT
if [[ "$1" == --stdin ]]; then
    head -c 1025 > "$candidate"
else
    cp -- "$1" "$candidate"
fi
validate_release "$candidate" || { echo 'Invalid release manifest.' >&2; exit 1; }
current="$root/state/current.env"
previous="$root/state/previous.env"
if [[ -f "$current" ]]; then
    validate_release "$current" || { echo 'Invalid current release state; investigate before continuing.' >&2; exit 1; }
fi
# Never let stale caller image variables override explicitly selected digests.
unset FITLOG_SHA FITLOG_IMAGE FITLOG_MIGRATION_IMAGE FITLOG_MIGRATION_CONNECTION_STRING
compose() {
    local manifest="$1"; shift
    docker compose --project-directory "$root" --env-file "$root/.env" --env-file "$manifest" -f "$root/compose.production.yaml" "$@"
}
echo 'Pulling both exact image digests before modifying the database or running services.'
compose "$candidate" --profile migration pull api migrate
# This checks connectivity/schema with the privileged identity only in this one-shot container.
# The approved migration must be backward compatible. No automatic Down migrations.
docker compose --project-directory "$root" --env-file "$root/.env" --env-file "$candidate" --env-file "$root/migration.env" \
    -f "$root/compose.production.yaml" --profile migration run --rm --no-deps migrate
echo 'Migration command succeeded. Starting the candidate API and HTTPS proxy.'
if compose "$candidate" up -d --wait --wait-timeout 120 api proxy && smoke_test "$domain"; then
    if [[ -f "$current" ]] && ! cmp -s "$current" "$candidate"; then
        cp -- "$current" "$previous.tmp"
        mv -- "$previous.tmp" "$previous"
    fi
    cp -- "$candidate" "$current.tmp"
    mv -- "$current.tmp" "$current"
    echo "Deployment successful: $(sed -n 's/^FITLOG_SHA=//p' "$current")"
    exit 0
fi
echo 'Candidate rollout failed. Database migrations are not reversed.' >&2
if [[ -f "$current" ]]; then
    echo 'Restoring the previous application digest.'
    if compose "$current" pull api && compose "$current" up -d --wait --wait-timeout 120 --no-deps api && smoke_test "$domain"; then
        echo 'Previous application restored. Deployment remains failed.' >&2
    else
        echo 'Rollback failed. Manual incident response required.' >&2
    fi
else
    compose "$candidate" stop api || true
    echo 'No previous release available. Candidate API stopped.' >&2
fi
exit 1
