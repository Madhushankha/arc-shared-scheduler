-- ============================================================
-- Arc.Shared.Scheduler — Initial Schema
-- ============================================================

CREATE TABLE IF NOT EXISTS schedules (
    id                      UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    system                  VARCHAR(64) NOT NULL,
    type                    VARCHAR(128) NOT NULL,
    status                  INTEGER NOT NULL DEFAULT 0,
    correlation_id          VARCHAR(256) NOT NULL,
    idempotency_key         VARCHAR(512) NOT NULL,
    payload                 JSONB NOT NULL,
    trigger_at              TIMESTAMPTZ NOT NULL,
    expires_at              TIMESTAMPTZ,
    recurrence_expression   VARCHAR(128),
    retry_count             INTEGER NOT NULL DEFAULT 0,
    max_retries             INTEGER NOT NULL DEFAULT 0,
    last_fired_at           TIMESTAMPTZ,
    next_trigger_at         TIMESTAMPTZ,
    created_at              TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at              TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version                 INTEGER NOT NULL DEFAULT 1,

    CONSTRAINT uq_schedules_idempotency_key UNIQUE (idempotency_key)
);

CREATE INDEX IF NOT EXISTS ix_schedules_system_type ON schedules (system, type);
CREATE INDEX IF NOT EXISTS ix_schedules_correlation_id ON schedules (correlation_id);
CREATE INDEX IF NOT EXISTS ix_schedules_created_at ON schedules (created_at);
CREATE INDEX IF NOT EXISTS ix_schedules_active_ready
    ON schedules (status, next_trigger_at)
    WHERE status IN (1, 7);

-- Schedule executions table (audit trail)
CREATE TABLE IF NOT EXISTS schedule_executions (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    schedule_id         UUID NOT NULL REFERENCES schedules(id),
    execution_number    INTEGER NOT NULL,
    outcome             INTEGER NOT NULL,
    executed_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    completed_at        TIMESTAMPTZ,
    duration_ms         INTEGER,
    trigger_source      VARCHAR(50) NOT NULL,
    error_message       TEXT,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS ix_executions_schedule_id ON schedule_executions (schedule_id);
CREATE INDEX IF NOT EXISTS ix_executions_executed_at ON schedule_executions (executed_at);
