#!/usr/bin/env bash
set -euo pipefail

PORT="${PORT:-8080}"
export PORT
export ASPNETCORE_URLS="${ASPNETCORE_URLS:-http://127.0.0.1:8080}"
export ASPNETCORE_FORWARDEDHEADERS_ENABLED="${ASPNETCORE_FORWARDEDHEADERS_ENABLED:-true}"
export HOSTNAME="${HOSTNAME:-127.0.0.1}"
export API_INTERNAL_URL="${API_INTERNAL_URL:-http://127.0.0.1:8080}"

if [[ -z "${ConnectionStrings__QubellMigrations:-}" ]]; then
  echo "ConnectionStrings__QubellMigrations is required" >&2
  exit 1
fi

if [[ -z "${ConnectionStrings__Qubell:-}" ]]; then
  export ConnectionStrings__Qubell="${ConnectionStrings__QubellMigrations}"
fi

if [[ "${RENDER_RESET_SCHEMA:-}" == "1" ]]; then
  if [[ -z "${PGHOST:-}" || -z "${PGUSER:-}" || -z "${PGPASSWORD:-}" || -z "${PGDATABASE:-}" ]]; then
    echo "RENDER_RESET_SCHEMA=1 requires PGHOST, PGUSER, PGPASSWORD, PGDATABASE" >&2
    exit 1
  fi
  echo "Resetting public schema on ${PGHOST}/${PGDATABASE}"
  export PGSSLMODE="${PGSSLMODE:-require}"
  psql -v ON_ERROR_STOP=1 <<'SQL'
DROP SCHEMA IF EXISTS public CASCADE;
CREATE SCHEMA public;
GRANT ALL ON SCHEMA public TO CURRENT_USER;
GRANT ALL ON SCHEMA public TO public;
SQL
fi

echo "Running migrator"
dotnet /app/migrator/Qubell.Migrator.dll

echo "Starting notification worker"
dotnet /app/notification/Qubell.NotificationWorker.dll &
echo "Starting maintenance worker"
dotnet /app/maintenance/Qubell.MaintenanceWorker.dll &
echo "Starting API on 127.0.0.1:8080"
dotnet /app/api/Qubell.API.dll &
echo "Starting web on 127.0.0.1:3000"
cd /app/web
PORT=3000 node server.js &

echo "Starting Caddy on :${PORT}"
exec caddy run --config /etc/caddy/Caddyfile --adapter caddyfile
