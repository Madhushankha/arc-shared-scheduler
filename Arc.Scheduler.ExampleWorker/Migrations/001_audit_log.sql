-- Audit log table — records every time a handler fires
CREATE TABLE IF NOT EXISTS schedule_audit_log (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    schedule_id     UUID NOT NULL,
    system          VARCHAR(64) NOT NULL,
    type            VARCHAR(128) NOT NULL,
    correlation_id  VARCHAR(256) NOT NULL,
    execution_number INTEGER NOT NULL,
    payload         JSONB,
    status          VARCHAR(32) NOT NULL,
    message         TEXT,
    fired_at        TIMESTAMPTZ NOT NULL,
    recorded_at     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_audit_log_schedule_id ON schedule_audit_log (schedule_id);
CREATE INDEX IF NOT EXISTS ix_audit_log_recorded_at ON schedule_audit_log (recorded_at);
CREATE INDEX IF NOT EXISTS ix_audit_log_type ON schedule_audit_log (type);
