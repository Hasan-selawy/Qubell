#!/usr/bin/env bash
# Runs once on first Postgres container start (as the POSTGRES_USER superuser).
# Creates qubell_owner (migrations) and qubell_app (DML only).
# Passwords must come from the environment — never hardcode them.
set -euo pipefail

if [[ -z "${QUBELL_OWNER_PASSWORD:-}" ]]; then
  echo "QUBELL_OWNER_PASSWORD must be set" >&2
  exit 1
fi

if [[ -z "${QUBELL_APP_PASSWORD:-}" ]]; then
  echo "QUBELL_APP_PASSWORD must be set" >&2
  exit 1
fi

DB="${POSTGRES_DB:-qubell}"

psql -v ON_ERROR_STOP=1 --username "${POSTGRES_USER}" --dbname "${DB}" \
  -v owner_password="${QUBELL_OWNER_PASSWORD}" \
  -v app_password="${QUBELL_APP_PASSWORD}" \
  -v db_name="${DB}" <<'EOSQL'
SELECT format('CREATE ROLE qubell_owner LOGIN PASSWORD %L', :'owner_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'qubell_owner')
\gexec

SELECT format('CREATE ROLE qubell_app LOGIN PASSWORD %L', :'app_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'qubell_app')
\gexec

SELECT format('ALTER DATABASE %I OWNER TO qubell_owner', :'db_name')
WHERE EXISTS (SELECT FROM pg_database WHERE datname = :'db_name')
\gexec

GRANT CONNECT ON DATABASE :"db_name" TO qubell_app;
GRANT CONNECT ON DATABASE :"db_name" TO qubell_owner;

GRANT USAGE ON SCHEMA public TO qubell_app;
GRANT USAGE ON SCHEMA public TO qubell_owner;
GRANT ALL ON SCHEMA public TO qubell_owner;

ALTER DEFAULT PRIVILEGES FOR ROLE qubell_owner IN SCHEMA public
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO qubell_app;
ALTER DEFAULT PRIVILEGES FOR ROLE qubell_owner IN SCHEMA public
  GRANT USAGE, SELECT ON SEQUENCES TO qubell_app;

GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO qubell_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO qubell_app;
EOSQL
