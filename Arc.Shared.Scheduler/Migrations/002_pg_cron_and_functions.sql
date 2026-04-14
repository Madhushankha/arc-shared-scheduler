-- ============================================================
-- Arc.Shared.Scheduler — PG Functions, Triggers, pg_cron
-- ============================================================

-- FUNCTION: promote_to_ready()
-- Called by pg_cron every 1 minute.
-- Moves Active schedules to Ready when within 5 min of trigger.
CREATE OR REPLACE FUNCTION promote_to_ready()
RETURNS INTEGER AS $$
DECLARE
    affected INTEGER;
    affected_ids TEXT;
BEGIN
    WITH promoted AS (
        UPDATE schedules
        SET status = 7,
            version = version + 1,
            updated_at = NOW()
        WHERE status = 1
          AND next_trigger_at IS NOT NULL
          AND next_trigger_at <= NOW() + INTERVAL '5 minutes'
        RETURNING id
    )
    SELECT COUNT(*), string_agg(id::text, ',')
    INTO affected, affected_ids
    FROM promoted;

    IF affected > 0 THEN
        PERFORM pg_notify('schedule_ready', affected_ids);
    END IF;

    RETURN affected;
END;
$$ LANGUAGE plpgsql;

-- FUNCTION: claim_schedule(id)
-- Called by ReadyStateService for single-row claim.
-- Returns full row so we skip a separate SELECT (saves 1 round-trip).
CREATE OR REPLACE FUNCTION claim_schedule(p_schedule_id UUID)
RETURNS SETOF schedules AS $$
BEGIN
    RETURN QUERY
    UPDATE schedules
    SET status = 2,
        version = version + 1,
        updated_at = NOW()
    WHERE id = p_schedule_id
      AND status IN (1, 7)
    RETURNING *;
END;
$$ LANGUAGE plpgsql;

-- FUNCTION: claim_due_schedules(batch_size)
-- Called by FallbackPollingService every 30 seconds.
-- Uses FOR UPDATE SKIP LOCKED for distributed locking.
CREATE OR REPLACE FUNCTION claim_due_schedules(p_batch_size INTEGER DEFAULT 50)
RETURNS TABLE(schedule_id UUID) AS $$
BEGIN
    RETURN QUERY
    WITH due AS (
        SELECT s.id
        FROM schedules s
        WHERE s.status IN (1, 7)
          AND s.next_trigger_at IS NOT NULL
          AND s.next_trigger_at <= NOW()
        ORDER BY s.next_trigger_at
        LIMIT p_batch_size
        FOR UPDATE SKIP LOCKED
    )
    UPDATE schedules
    SET status = 2,
        version = version + 1,
        updated_at = NOW()
    FROM due
    WHERE schedules.id = due.id
    RETURNING schedules.id;
END;
$$ LANGUAGE plpgsql;

-- FUNCTION: recover_stuck_schedules()
-- Called by pg_cron every 5 minutes.
-- Reverts schedules stuck in Executing for > 5 minutes back to Active.
CREATE OR REPLACE FUNCTION recover_stuck_schedules()
RETURNS INTEGER AS $$
DECLARE
    affected INTEGER;
BEGIN
    UPDATE schedules
    SET status = 1,
        version = version + 1,
        updated_at = NOW()
    WHERE status = 2
      AND updated_at < NOW() - INTERVAL '5 minutes';

    GET DIAGNOSTICS affected = ROW_COUNT;
    RETURN affected;
END;
$$ LANGUAGE plpgsql;

-- TRIGGER: Auto-NOTIFY when any row transitions to Ready
CREATE OR REPLACE FUNCTION notify_schedule_ready()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.status = 7 AND (OLD IS NULL OR OLD.status != 7) THEN
        PERFORM pg_notify('schedule_ready', NEW.id::text);
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_schedule_ready ON schedules;
CREATE TRIGGER trg_schedule_ready
    AFTER INSERT OR UPDATE ON schedules
    FOR EACH ROW
    EXECUTE FUNCTION notify_schedule_ready();

-- pg_cron JOBS (uncomment after pg_cron extension is enabled on RDS)
-- SELECT cron.schedule('promote-ready',   '* * * * *',     $$SELECT promote_to_ready()$$);
-- SELECT cron.schedule('recover-stuck',   '*/5 * * * *',   $$SELECT recover_stuck_schedules()$$);
