#!/bin/sh
# Runs once, when the postgres container starts with an EMPTY data volume
# (docker-entrypoint-initdb.d). To re-run it: docker compose down -v.
#
# Least privilege (DECISIONS.md D13):
#   tasktracker_migrator  owns the database and schema; used only by the
#                         startup migration runner and the Development seed.
#   tasktracker_app       may only read and write rows; used by every request.
set -eu

: "${MIGRATOR_DB_PASSWORD:?MIGRATOR_DB_PASSWORD must be set}"
: "${APP_DB_PASSWORD:?APP_DB_PASSWORD must be set}"

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
     -v migrator_password="$MIGRATOR_DB_PASSWORD" \
     -v app_password="$APP_DB_PASSWORD" <<'SQL'
CREATE ROLE tasktracker_migrator LOGIN PASSWORD :'migrator_password';
CREATE ROLE tasktracker_app      LOGIN PASSWORD :'app_password';

-- The migrator owns the database and its public schema.
ALTER DATABASE :"DBNAME" OWNER TO tasktracker_migrator;
ALTER SCHEMA public OWNER TO tasktracker_migrator;

-- Nobody else may connect or create objects.
REVOKE ALL ON DATABASE :"DBNAME" FROM PUBLIC;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT CONNECT ON DATABASE :"DBNAME" TO tasktracker_app;
GRANT USAGE ON SCHEMA public TO tasktracker_app;

-- Every table the migrator creates is readable and writable by the app,
-- but the app never owns anything, so it cannot ALTER, DROP or TRUNCATE.
ALTER DEFAULT PRIVILEGES FOR ROLE tasktracker_migrator IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO tasktracker_app;
SQL
