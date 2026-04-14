-- Enable pg_cron extension
CREATE EXTENSION IF NOT EXISTS pg_cron;

-- Grant usage to postgres user
GRANT USAGE ON SCHEMA cron TO postgres;

-- Schedule: promote Active → Ready every 1 minute
SELECT cron.schedule('promote-ready', '* * * * *', $$SELECT promote_to_ready()$$);

-- Schedule: recover stuck Executing schedules every 5 minutes
SELECT cron.schedule('recover-stuck', '*/5 * * * *', $$SELECT recover_stuck_schedules()$$);
