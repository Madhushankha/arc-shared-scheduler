using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.Services;
using Npgsql;
using ILogger = Arc.Shared.Log.ILogger;

namespace Arc.Scheduler.ExampleWorker;

/// <summary>
/// On startup: creates the audit_log table and seeds various test schedules
/// covering every edge case — one-shot, recurring, cancellation, expiry,
/// different payload shapes, different types, different timing.
///
/// After startup, query:
///   SELECT * FROM schedules ORDER BY created_at;
///   SELECT * FROM schedule_executions ORDER BY executed_at;
///   SELECT * FROM schedule_audit_log ORDER BY recorded_at;
/// </summary>
public class SeedDataService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _config;
    private readonly ILogger _logger;

    public SeedDataService(IServiceProvider serviceProvider, IConfiguration config, ILogger logger)
    {
        _serviceProvider = serviceProvider;
        _config = config;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        // Wait for scheduler startup (migration + handler registration)
        await Task.Delay(3000, ct);

        await RunAuditLogMigration(ct);
        await SeedAllSchedules(ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private async Task RunAuditLogMigration(CancellationToken ct)
    {
        try
        {
            var connStr = _config.GetConnectionString("SchedulerDb");
            await using var conn = new NpgsqlConnection(connStr);
            await conn.OpenAsync(ct);

            // Try Docker path first, then local dev path
            var migrationPath = Path.Combine(AppContext.BaseDirectory, "Migrations", "001_audit_log.sql");
            if (!File.Exists(migrationPath))
                migrationPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Migrations", "001_audit_log.sql");

            var sql = await File.ReadAllTextAsync(migrationPath, ct);

            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync(ct);
            _logger.LogInfo("[Seed] Audit log table ready");
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"[Seed] Audit log migration: {ex.Message}");
        }
    }

    private async Task SeedAllSchedules(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var scheduler = scope.ServiceProvider.GetRequiredService<ISchedulerService>();
        var now = DateTimeOffset.UtcNow;

        var tomorrow = now.AddDays(1).Date.Add(new TimeSpan(9, 0, 0)); // Tomorrow 09:00 UTC

        _logger.LogInfo("[Seed] ═══════════════════════════════════════════════");
        _logger.LogInfo("[Seed] Creating test schedules with production-like timings...");
        _logger.LogInfo("[Seed] ═══════════════════════════════════════════════");

        // ────────────────────────────────────────────────────────────
        // 1. ONE-SHOT — Fires in 1 hour, simple payload
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "oneshot-1h-001",
            TriggerAt = now.AddHours(1),
            Payload = new
            {
                test_case = "one_shot_1_hour",
                message = "Fires in 1 hour, then status = Completed"
            }
        }, "ONE-SHOT: fires in 1 hour");

        // ────────────────────────────────────────────────────────────
        // 2. ONE-SHOT — Fires in 5 hours, complex nested payload
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "oneshot-5h-002",
            TriggerAt = now.AddHours(5),
            Payload = new
            {
                test_case = "one_shot_5_hours",
                flight = new
                {
                    flight_id = "AC123",
                    departure = new { airport = "YUL", time = "2026-04-12T08:00:00Z" },
                    arrival = new { airport = "YYZ", time = "2026-04-12T09:30:00Z" }
                },
                passengers = new[]
                {
                    new { pnr = "ABC123", name = "John Doe", tier = "elite" },
                    new { pnr = "DEF456", name = "Jane Smith", tier = "standard" }
                },
                metadata = new
                {
                    source = "eds",
                    change_type = "schedule_change",
                    original_departure = "2026-04-12T07:00:00Z",
                    delay_minutes = 60
                }
            }
        }, "ONE-SHOT: fires in 5 hours, complex flight payload");

        // ────────────────────────────────────────────────────────────
        // 3. ONE-SHOT — Fires tomorrow 09:00 UTC
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "oneshot-tomorrow-003",
            TriggerAt = tomorrow,
            Payload = new
            {
                test_case = "one_shot_tomorrow",
                message = $"Fires tomorrow at {tomorrow:yyyy-MM-dd HH:mm} UTC"
            }
        }, $"ONE-SHOT: fires tomorrow at {tomorrow:HH:mm} UTC");

        // ────────────────────────────────────────────────────────────
        // 4. RECURRING — Every 6 hours, 4 times/day for 7 days
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "recurring-6h-004",
            TriggerAt = now.AddHours(1),
            ExpiresAt = now.AddDays(7),
            RecurrenceExpression = "rate(6 hours)",
            MaxRetries = 28,           // 4 per day * 7 days
            Payload = new
            {
                test_case = "recurring_6_hours",
                description = "Fires every 6 hours for 7 days (28 executions max)",
                claim = new { claim_id = "CLM-001", regulation = "APPR", amount = 450.00 }
            }
        }, "RECURRING: every 6 hours, 7 days, max 28 fires");

        // ────────────────────────────────────────────────────────────
        // 5. RECURRING — Daily at same time for 30 days
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "recurring-daily-005",
            TriggerAt = tomorrow,
            ExpiresAt = now.AddDays(30),
            RecurrenceExpression = "rate(24 hours)",
            MaxRetries = 30,
            Payload = new
            {
                test_case = "recurring_daily",
                description = "Daily check for 30 days",
                report = new { type = "daily_summary", recipients = new[] { "ops@company.com", "dev@company.com" } }
            }
        }, "RECURRING: daily for 30 days");

        // ────────────────────────────────────────────────────────────
        // 6. RECURRING — Every 1 hour, expires in 12 hours
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "recurring-1h-006",
            TriggerAt = now.AddHours(1),
            ExpiresAt = now.AddHours(12),
            RecurrenceExpression = "rate(1 hours)",
            MaxRetries = 12,
            Payload = new
            {
                test_case = "recurring_hourly",
                description = "Hourly health check for 12 hours",
                targets = new[] { "database", "cache", "api_gateway" }
            }
        }, "RECURRING: every 1 hour for 12 hours");

        // ────────────────────────────────────────────────────────────
        // 7. WILL BE CANCELLED — Scheduled for 2 hours, cancelled now
        // ────────────────────────────────────────────────────────────
        var cancelTarget = await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "cancel-test-007",
            TriggerAt = now.AddHours(2),
            Payload = new
            {
                test_case = "will_be_cancelled",
                description = "Scheduled for 2h from now but cancelled immediately — should NEVER fire"
            }
        }, "CANCEL TEST: scheduled for 2h, will be cancelled now");

        if (cancelTarget != null)
        {
            await Task.Delay(500, ct);
            var cancelled = await scheduler.CancelAsync(cancelTarget.Id);
            _logger.LogInfo($"[Seed]   → Cancelled: {cancelled} | ID: {cancelTarget.Id}");
        }

        // ────────────────────────────────────────────────────────────
        // 8. RECURRING CANCEL — Create recurring, cancel after creation
        // ────────────────────────────────────────────────────────────
        var cancelRecurring = await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "cancel-recurring-008",
            TriggerAt = now.AddHours(3),
            ExpiresAt = now.AddDays(7),
            RecurrenceExpression = "rate(6 hours)",
            MaxRetries = 28,
            Payload = new
            {
                test_case = "recurring_cancelled",
                description = "Recurring schedule that gets cancelled — proves cancellation stops future fires"
            }
        }, "CANCEL RECURRING: created then cancelled, no fires should happen");

        if (cancelRecurring != null)
        {
            await Task.Delay(500, ct);
            await scheduler.CancelAsync(cancelRecurring.Id);
            _logger.LogInfo($"[Seed]   → Recurring cancelled: {cancelRecurring.Id}");
        }

        // ────────────────────────────────────────────────────────────
        // 9. WILL EXPIRE — Recurring with max 3 retries, hourly
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "expire-test-009",
            TriggerAt = now.AddHours(1),
            ExpiresAt = now.AddDays(3),
            RecurrenceExpression = "rate(1 hours)",
            MaxRetries = 3,
            Payload = new
            {
                test_case = "will_expire_after_3",
                description = "Fires 3 times (hourly) then Expired — max_retries reached before expiry date"
            }
        }, "EXPIRE TEST: hourly, max 3 fires then Expired");

        // ────────────────────────────────────────────────────────────
        // 10. DIFFERENT SYSTEM — EDS system, proves isolation
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "eds",
            Type = "audit_log",
            CorrelationId = "eds-recheck-010",
            TriggerAt = now.AddHours(2),
            Payload = new
            {
                test_case = "eds_system",
                description = "Belongs to 'eds' system. Query with system=example won't show this.",
                flight_id = "AC456",
                pnr = "XYZ789",
                change_type = "schedule_change"
            }
        }, "SYSTEM ISOLATION: 'eds' system, invisible to 'example' queries");

        // ────────────────────────────────────────────────────────────
        // 11. DIFFERENT SYSTEM — DDS system
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "dds",
            Type = "audit_log",
            CorrelationId = "dds-claim-011",
            TriggerAt = now.AddHours(4),
            ExpiresAt = now.AddDays(90),
            RecurrenceExpression = "rate(24 hours)",
            MaxRetries = 90,
            Payload = new
            {
                test_case = "dds_system",
                description = "DDS daily claim check for 90 days",
                claim_id = "CLM-555",
                regulation = "EU261",
                compensation_eur = 600
            }
        }, "SYSTEM ISOLATION: 'dds' system, daily for 90 days");

        // ────────────────────────────────────────────────────────────
        // 12. DIFFERENT HANDLER — send_email type
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "send_email",
            CorrelationId = "email-test-012",
            TriggerAt = now.AddHours(1).AddMinutes(30),
            Payload = new
            {
                to = "admin@company.com",
                subject = "Scheduled Report Ready",
                body = "Your daily report has been generated."
            }
        }, "DIFFERENT HANDLER: send_email, fires in 1.5 hours");

        // ────────────────────────────────────────────────────────────
        // 13. DUPLICATE KEY — Same correlationId as #1, should fail
        // ────────────────────────────────────────────────────────────
        await TryCreate(scheduler, new CreateScheduleRequest
        {
            System = "example",
            Type = "audit_log",
            CorrelationId = "oneshot-1h-001",
            TriggerAt = now.AddHours(2),
            Payload = new { test_case = "duplicate_should_fail" }
        }, "DUPLICATE KEY: same as #1, should get DuplicateScheduleException");

        // ────────────────────────────────────────────────────────────
        _logger.LogInfo("[Seed] ═══════════════════════════════════════════════");
        _logger.LogInfo("[Seed] All test schedules created! Query the data:");
        _logger.LogInfo("[Seed]");
        _logger.LogInfo("[Seed]   -- All schedules with status:");
        _logger.LogInfo("[Seed]   SELECT id, system, type, status, correlation_id, retry_count, max_retries, next_trigger_at FROM schedules ORDER BY created_at;");
        _logger.LogInfo("[Seed]");
        _logger.LogInfo("[Seed]   -- Execution audit trail:");
        _logger.LogInfo("[Seed]   SELECT e.execution_number, e.outcome, e.trigger_source, e.duration_ms, s.correlation_id FROM schedule_executions e JOIN schedules s ON s.id = e.schedule_id ORDER BY e.executed_at;");
        _logger.LogInfo("[Seed]");
        _logger.LogInfo("[Seed]   -- Handler audit log (what actually fired):");
        _logger.LogInfo("[Seed]   SELECT type, correlation_id, execution_number, status, message, fired_at FROM schedule_audit_log ORDER BY recorded_at;");
        _logger.LogInfo("[Seed] ═══════════════════════════════════════════════");
    }

    private async Task<Arc.Shared.Scheduler.DTOs.Responses.ScheduleResponse?> TryCreate(
        ISchedulerService scheduler, CreateScheduleRequest request, string description)
    {
        try
        {
            var result = await scheduler.CreateScheduleAsync(request);
            _logger.LogInfo($"[Seed] ✓ {description}");
            _logger.LogInfo($"[Seed]   ID: {result.Id} | Status: {result.Status} | Trigger: {result.TriggerAt:HH:mm:ss}");
            return result;
        }
        catch (DuplicateScheduleException ex)
        {
            _logger.LogInfo($"[Seed] ✗ {description}");
            _logger.LogInfo($"[Seed]   DUPLICATE detected (correct!) — existing ID: {ex.ExistingId}");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogInfo($"[Seed] ✗ {description}");
            _logger.LogInfo($"[Seed]   ERROR: {ex.Message}");
            return null;
        }
    }
}
