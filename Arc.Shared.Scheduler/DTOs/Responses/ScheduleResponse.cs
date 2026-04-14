namespace Arc.Shared.Scheduler.DTOs.Responses;

public class ScheduleResponse
{
    public Guid Id { get; set; }
    public string System { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTimeOffset TriggerAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? RecurrenceExpression { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public string? Payload { get; set; }
    public DateTimeOffset? NextTriggerAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
