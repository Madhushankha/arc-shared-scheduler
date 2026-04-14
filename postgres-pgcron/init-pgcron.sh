#!/bin/bash
set -e

# Wait for PostgreSQL to be fully ready
until pg_isready -U postgres; do
  echo "Waiting for PostgreSQL..."
  sleep 1
done

# Enable pg_cron and schedule jobs
psql -v ON_ERROR_STOP=1 -U postgres -d scheduler_db <<-EOSQL
    -- Enable pg_cron extension
    CREATE EXTENSION IF NOT EXISTS pg_cron;
    GRANT USAGE ON SCHEMA cron TO postgres;

    -- Schedule: promote Active → Ready every 1 minute
    SELECT cron.schedule('promote-ready', '* * * * *', \$\$SELECT promote_to_ready()\$\$);

    -- Schedule: recover stuck Executing schedules every 5 minutes
    SELECT cron.schedule('recover-stuck', '*/5 * * * *', \$\$SELECT recover_stuck_schedules()\$\$);
EOSQL

echo "pg_cron enabled and jobs scheduled!"
