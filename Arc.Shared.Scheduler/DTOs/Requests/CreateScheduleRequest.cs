namespace Arc.Shared.Scheduler.DTOs.Requests;

public class CreateScheduleRequest
{
    public string System { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public DateTimeOffset TriggerAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? RecurrenceExpression { get; set; }
    public int MaxRetries { get; set; } = 0;
    public object Payload { get; set; } = new { };
    public string? IdempotencyKey { get; set; }
}
