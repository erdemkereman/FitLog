#!/usr/bin/env bash
set -euo pipefail
[[ "${BRANCH_NAME:-}" == main ]] || { echo 'Registry publication is restricted to main.' >&2; exit 1; }
: "${FITLOG_REGISTRY:?}" "${FITLOG_IMAGE_REPO:?}" "${FITLOG_MIGRATION_REPO:?}" "${FITLOG_TAG:?}" "${FITLOG_SHA:?}" "${REGISTRY_USER:?}" "${REGISTRY_TOKEN:?}"
[[ "$FITLOG_SHA" =~ ^[0-9a-f]{40}$ ]] || exit 1

# Isolate credentials from other jobs on the agent. No token in command-line arguments.
export DOCKER_CONFIG
DOCKER_CONFIG=$(mktemp -d)
chmod 700 "$DOCKER_CONFIG"
trap 'docker logout "$FITLOG_REGISTRY" >/dev/null 2>&1 || true; rm -rf -- "$DOCKER_CONFIG"' EXIT
printf '%s' "$REGISTRY_TOKEN" | docker login "$FITLOG_REGISTRY" --username "$REGISTRY_USER" --password-stdin
mkdir -p artifacts
rm -f artifacts/release.env
publish() {
    local repo="$1" digest output
    output=$(docker push "$repo:$FITLOG_TAG" | tee /dev/stderr)
    digest=$(awk '/digest: sha256:/ {for(i=1;i<NF;i++) if($i=="digest:") print $(i+1)}' <<< "$output" | tail -n 1)
    [[ "$digest" =~ ^sha256:[0-9a-f]{64}$ ]] || { echo 'Missing registry digest from push.' >&2; return 1; }
    printf '%s@%s\n' "$repo" "$digest"
}
api=$(publish "$FITLOG_IMAGE_REPO")
migration=$(publish "$FITLOG_MIGRATION_REPO")
printf 'FITLOG_SHA=%s\nFITLOG_IMAGE=%s\nFITLOG_MIGRATION_IMAGE=%s\n' "$FITLOG_SHA" "$api" "$migration" > artifacts/release.env
cat artifacts/release.env
