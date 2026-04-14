using Arc.Shared.Scheduler;
using Npgsql;
using ILogger = Arc.Shared.Log.ILogger;

namespace Arc.Scheduler.ExampleWorker.Handlers;

/// <summary>
/// Writes every schedule execution into the schedule_audit_log table.
/// This proves the handler fires, records the timestamp, payload, and execution number.
/// Query the table to see the full history of what fired and when.
/// </summary>
public class AuditLogHandler : IScheduleHandler
{
    private readonly IConfiguration _config;
    private readonly ILogger _logger;

    public AuditLogHandler(IConfiguration config, ILogger logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task HandleAsync(ScheduleContext context, CancellationToken ct)
    {
        var connectionString = _config.GetConnectionString("SchedulerDb");

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = new NpgsqlCommand(@"
            INSERT INTO schedule_audit_log
                (schedule_id, system, type, correlation_id, execution_number, payload, status, message, fired_at)
            VALUES
                (@scheduleId, @system, @type, @correlationId, @executionNumber, @payload::jsonb, @status, @message, @firedAt)",
            conn);

        cmd.Parameters.AddWithValue("scheduleId", context.ScheduleId);
        cmd.Parameters.AddWithValue("system", context.System);
        cmd.Parameters.AddWithValue("type", context.Type);
        cmd.Parameters.AddWithValue("correlationId", context.CorrelationId);
        cmd.Parameters.AddWithValue("executionNumber", context.ExecutionNumber);
        cmd.Parameters.AddWithValue("payload", context.Payload);
        cmd.Parameters.AddWithValue("status", "handled");
        cmd.Parameters.AddWithValue("message", $"Execution #{context.ExecutionNumber} fired at {context.FiredAt:O}");
        cmd.Parameters.AddWithValue("firedAt", context.FiredAt);

        await cmd.ExecuteNonQueryAsync(ct);

        _logger.LogInfo($"[AuditLog] Recorded execution #{context.ExecutionNumber} for {context.Type} | CorrelationId: {context.CorrelationId}");
    }
}
