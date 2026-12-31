#!/usr/bin/env bash
# Common validation helpers for the VPS. Source only this repository-owned file.
validate_release() {
    local file="$1" line sha_count=0 api_count=0 migration_count=0
    [[ -f "$file" && $(wc -c < "$file") -le 1024 ]] || return 1
    while IFS= read -r line || [[ -n "$line" ]]; do
        if [[ "$line" =~ ^FITLOG_SHA=[0-9a-f]{40}$ ]]; then
            sha_count=$((sha_count+1))
        elif [[ "$line" =~ ^FITLOG_IMAGE=ghcr\.io/erdemkereman/fitlog-api@sha256:[0-9a-f]{64}$ ]]; then
            api_count=$((api_count+1))
        elif [[ "$line" =~ ^FITLOG_MIGRATION_IMAGE=ghcr\.io/erdemkereman/fitlog-migrations@sha256:[0-9a-f]{64}$ ]]; then
            migration_count=$((migration_count+1))
        else
            return 1
        fi
    done < "$file"
    [[ $sha_count -eq 1 && $api_count -eq 1 && $migration_count -eq 1 ]]
}

read_domain() {
    local file="$1" domain
    domain=$(sed -n 's/^FITLOG_DOMAIN=//p' "$file")
    [[ "$domain" =~ ^[a-zA-Z0-9]([a-zA-Z0-9-]*[a-zA-Z0-9])?(\.[a-zA-Z0-9]([a-zA-Z0-9-]*[a-zA-Z0-9])?)+$ ]] || {
        echo 'FITLOG_DOMAIN must contain only a real DNS hostname.' >&2
        return 1
    }
    [[ "$domain" != api.example.com ]] || { echo 'Replace the example domain.' >&2; return 1; }
    printf '%s\n' "$domain"
}

smoke_test() {
    local domain="$1" attempts="${2:-12}" status live ready i
    for ((i=1; i<=attempts; i++)); do
        if live=$(curl --proto '=https' -fsS --connect-timeout 5 --max-time 8 "https://$domain/health/live") &&
           [[ "$live" == Healthy ]] &&
           ready=$(curl --proto '=https' -fsS --connect-timeout 5 --max-time 8 "https://$domain/health/ready") &&
           [[ "$ready" == Healthy ]] &&
           status=$(curl --proto '=https' -sS -o /dev/null -w '%{http_code}' --connect-timeout 5 --max-time 8 "https://$domain/api/Workout") &&
           [[ "$status" == 401 ]]; then
            echo 'HTTPS liveness, readiness and authenticated-route smoke check passed.'
            return 0
        fi
        [[ $i -eq $attempts ]] || sleep 5
    done
    echo 'Public HTTPS smoke test failed.' >&2
    return 1
}
