using Arc.Shared.Scheduler.Models.Enums;

namespace Arc.Shared.Scheduler.Models.Entities;

public class Schedule
{
    public Guid Id { get; set; }
    public string System { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public ScheduleStatus Status { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Payload { get; set; } = "{}";
    public DateTimeOffset TriggerAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? RecurrenceExpression { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; }
    public DateTimeOffset? LastFiredAt { get; set; }
    public DateTimeOffset? NextTriggerAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; } = 1;

    public ICollection<ScheduleExecution> Executions { get; set; } = new List<ScheduleExecution>();
}
