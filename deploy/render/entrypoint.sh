#!/usr/bin/env bash
set -euo pipefail

export PORT="${PORT:-8080}"
export ASPNETCORE_URLS="http://127.0.0.1:8081"
export ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
export API_INTERNAL_URL="http://127.0.0.1:8081"
export SINGLE_HOST="${SINGLE_HOST:-true}"
export App__SingleHost="$SINGLE_HOST"
export NODE_OPTIONS="${NODE_OPTIONS:---max-old-space-size=192}"
export DOTNET_gcServer=0

if [[ "$PORT" == "8081" || "$PORT" == "3000" ]]; then
  echo "PORT must differ from the internal API (8081) and web (3000) ports" >&2
  exit 1
fi
for name in ConnectionStrings__QubellMigrations ConnectionStrings__Qubell; do
  if [[ -z "${!name:-}" ]]; then
    echo "$name is required" >&2
    exit 1
  fi
done

# Never reset a database during deployment or restart. Migrations are additive.
if [[ "${RENDER_RESET_SCHEMA:-0}" == "1" ]]; then
  echo "Remove RENDER_RESET_SCHEMA: destructive startup resets are no longer supported" >&2
  exit 1
fi

pids=()
cleanup() {
  trap - EXIT TERM INT
  rm -f /tmp/qubell-ready
  if (( ${#pids[@]} )); then
    kill "${pids[@]}" 2>/dev/null || true
    wait "${pids[@]}" 2>/dev/null || true
  fi
}
trap cleanup EXIT
trap 'exit 143' TERM
trap 'exit 130' INT

# Bind the public port first so Render cannot select Next's internal port.
rm -f /tmp/qubell-ready
echo "Starting Caddy on :${PORT} (not ready yet)"
caddy run --config /etc/caddy/Caddyfile --adapter caddyfile &
pids+=("$!")

echo "Running migrator"
dotnet /app/migrator/Qubell.Migrator.dll &
pids+=("$!")
wait "${pids[1]}"
pids=("${pids[0]}")

echo "Starting API on 127.0.0.1:8081"
dotnet /app/api/Qubell.API.dll &
pids+=("$!")
echo "Starting web on :3000"
(
  cd /app/web
  export PORT=3000 HOSTNAME=0.0.0.0
  exec node server.js
) &
pids+=("$!")

if [[ "${ENABLE_WORKERS:-1}" == "1" ]]; then
  echo "Starting notification and maintenance workers"
  dotnet /app/notification/Qubell.NotificationWorker.dll &
  pids+=("$!")
  dotnet /app/maintenance/Qubell.MaintenanceWorker.dll &
  pids+=("$!")
else
  echo "Workers disabled explicitly; push delivery and cleanup are unavailable" >&2
fi

# Render allows startup time. Do not report healthy until the real app is ready.
ready=0
for ((attempt=0; attempt<120; attempt++)); do
  for pid in "${pids[@]}"; do
    if ! kill -0 "$pid" 2>/dev/null; then
      echo "A required process exited during startup" >&2
      exit 1
    fi
  done
  if curl -fsS --max-time 2 http://127.0.0.1:8081/health >/dev/null 2>&1 \
    && curl -fsS --max-time 2 -H "Host: ${ROOT_DOMAIN}" http://127.0.0.1:3000/ >/dev/null 2>&1; then
    ready=1
    break
  fi
  sleep 1
done
if [[ "$ready" != "1" ]]; then
  echo "API or web did not become ready within the startup window" >&2
  exit 1
fi

touch /tmp/qubell-ready
echo "Qubell is ready on :${PORT}"

# Any child exit must restart the whole service, not leave a half-working site.
status=0
wait -n "${pids[@]}" || status=$?
echo "A required process exited (status ${status}); stopping the service" >&2
exit 1
