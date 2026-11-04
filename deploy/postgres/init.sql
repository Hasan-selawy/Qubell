-- Runs once on first Postgres container start (as the POSTGRES_USER superuser).
-- Expects POSTGRES_DB=qubell (or connect to the qubell database after create).
-- Creates the migration owner and the least-privilege app role.

DO $$
BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'qubell_owner') THEN
    CREATE ROLE qubell_owner LOGIN PASSWORD 'qubell_owner';
  END IF;

  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'qubell_app') THEN
    CREATE ROLE qubell_app LOGIN PASSWORD 'qubell_app';
  END IF;
END
$$;

-- Prefer qubell_owner as database owner when the DB already exists (docker POSTGRES_DB).
DO $$
BEGIN
  IF EXISTS (SELECT FROM pg_database WHERE datname = 'qubell') THEN
    EXECUTE 'ALTER DATABASE qubell OWNER TO qubell_owner';
  END IF;
END
$$;

GRANT CONNECT ON DATABASE qubell TO qubell_app;
GRANT CONNECT ON DATABASE qubell TO qubell_owner;

\connect qubell

GRANT USAGE ON SCHEMA public TO qubell_app;
GRANT USAGE ON SCHEMA public TO qubell_owner;
GRANT ALL ON SCHEMA public TO qubell_owner;

ALTER DEFAULT PRIVILEGES FOR ROLE qubell_owner IN SCHEMA public
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO qubell_app;
ALTER DEFAULT PRIVILEGES FOR ROLE qubell_owner IN SCHEMA public
  GRANT USAGE, SELECT ON SEQUENCES TO qubell_app;

GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO qubell_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO qubell_app;
