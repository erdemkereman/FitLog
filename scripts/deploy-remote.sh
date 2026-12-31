#!/usr/bin/env bash
set -euo pipefail
[[ "${BRANCH_NAME:-}" == main ]] || exit 1
: "${DEPLOY_USER:?}" "${DEPLOY_HOST:?}" "${DEPLOY_KEY:?}" "${DEPLOY_KNOWN_HOSTS:?}"
[[ "$DEPLOY_USER" =~ ^[a-z_][a-z0-9_-]*$ && "$DEPLOY_HOST" =~ ^[a-zA-Z0-9][a-zA-Z0-9.-]*$ ]] || {
    echo 'Invalid deploy target.' >&2; exit 1;
}
source deploy/scripts/lib.sh
validate_release artifacts/release.env || { echo 'Invalid release artifact.' >&2; exit 1; }
# The remote script and compose file are installed and reviewed during server setup.
# Only the small, non-secret digest manifest is transported over SSH.
ssh -T -o BatchMode=yes -o StrictHostKeyChecking=yes -o IdentitiesOnly=yes \
    -o UserKnownHostsFile="$DEPLOY_KNOWN_HOSTS" -o ConnectTimeout=10 \
    -i "$DEPLOY_KEY" "$DEPLOY_USER@$DEPLOY_HOST" \
    'bash /opt/fitlog/scripts/deploy.sh --stdin --approved-compatible' < artifacts/release.env
