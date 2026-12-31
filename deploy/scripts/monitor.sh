#!/usr/bin/env bash
set -euo pipefail
umask 077
root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
source "$root/scripts/lib.sh"
domain=$(read_domain "$root/.env")
mkdir -p "$root/state"
exec 9>"$root/state/monitor.lock"
flock -n 9 || exit 0
limit_disk="${MONITOR_DISK_PERCENT:-85}"
limit_memory="${MONITOR_MEMORY_PERCENT:-90}"
[[ "$limit_disk" =~ ^[0-9]{1,2}$ && "$limit_memory" =~ ^[0-9]{1,2}$ ]] || { echo 'Invalid resource limits.' >&2; exit 2; }

issues=()
if ! smoke_test "$domain" 1; then issues+=("HTTPS/API/SQL readiness or authentication check failed"); fi
if services=$(docker ps --filter 'label=com.docker.compose.project=fitlog-prod' --format '{{.Label "com.docker.compose.service"}}'); then
    grep -qx 'api' <<<"$services" || issues+=("API container missing")
    grep -qx 'proxy' <<<"$services" || issues+=("Proxy container missing")
else
    issues+=("Docker unavailable")
fi
disk=$(df -P "$root" | awk 'NR==2 {gsub(/%/,"",$5);print $5}')
docker_dir=$(docker info --format '{{.DockerRootDir}}' 2>/dev/null || true)
if [[ -n "$docker_dir" ]]; then
    docker_disk=$(df -P "$docker_dir" 2>/dev/null | awk 'NR==2 {gsub(/%/,"",$5);print $5}' || true)
    if [[ "$docker_disk" =~ ^[0-9]+$ && "$docker_disk" -gt "$disk" ]]; then disk="$docker_disk"; fi
fi
memory=$(awk '/^MemTotal:/ {total=$2} /^MemAvailable:/ {available=$2} END {if(total>0) printf "%d",100*(total-available)/total}' /proc/meminfo)
[[ "$disk" =~ ^[0-9]+$ && "$memory" =~ ^[0-9]+$ ]] || { echo 'Resource metrics unavailable.' >&2; exit 2; }
echo "Disk used: $disk%; RAM used: $memory%"
if ((disk >= limit_disk)); then issues+=("Disk threshold exceeded"); fi
if ((memory >= limit_memory)); then issues+=("Memory threshold exceeded"); fi
# Emit CPU and RAM metrics per service into journald; no credentials or payloads.
ids=$(docker ps -q --filter 'label=com.docker.compose.project=fitlog-prod' 2>/dev/null || true)
if [[ -n "$ids" ]]; then
    readarray -t containers <<< "$ids"
    timeout 20 docker stats --no-stream --format '{{.Name}} CPU={{.CPUPerc}} RAM={{.MemUsage}}' "${containers[@]}" || true
fi
state=healthy
message="FitLog is healthy"
if ((${#issues[@]})); then
    state=degraded
    message="FitLog degraded: ${issues[*]}"
fi
printf '%s\n' "$message"
old=$(cat "$root/state/monitor.status" 2>/dev/null || true)
if [[ "$old" != "$state" ]]; then
    # Optional explicit HTTPS destination supporting a JSON {"text": "..."} payload.
    # On failure leave the previous state unchanged so the next check retries.
    if [[ -n "${MONITOR_WEBHOOK_URL:-}" ]]; then
        [[ "$MONITOR_WEBHOOK_URL" == https://* ]] || { echo 'Monitor webhook must use HTTPS.' >&2; exit 2; }
        payload=$(python3 -c 'import json,sys; print(json.dumps({"text": sys.argv[1]}))' "$message")
        if ! curl --proto '=https' -fsS --max-time 10 --connect-timeout 5 \
            -H 'Content-Type: application/json' --data-binary "$payload" "$MONITOR_WEBHOOK_URL" >/dev/null 2>&1; then
            echo 'Webhook delivery failed; will retry.' >&2
            exit 1
        fi
    fi
    printf '%s\n' "$state" > "$root/state/monitor.status.tmp"
    mv "$root/state/monitor.status.tmp" "$root/state/monitor.status"
fi
[[ "$state" == healthy ]]
