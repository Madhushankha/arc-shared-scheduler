namespace Arc.Shared.Scheduler.DTOs.Responses;

public class ScheduleExecutionResponse
{
    public Guid Id { get; set; }
    public Guid ScheduleId { get; set; }
    public int ExecutionNumber { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public DateTimeOffset ExecutedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int? DurationMs { get; set; }
    public string TriggerSource { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}
