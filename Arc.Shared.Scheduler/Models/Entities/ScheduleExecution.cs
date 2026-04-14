using Arc.Shared.Scheduler.Models.Enums;

namespace Arc.Shared.Scheduler.Models.Entities;

public class ScheduleExecution
{
    public Guid Id { get; set; }
    public Guid ScheduleId { get; set; }
    public int ExecutionNumber { get; set; }
    public ExecutionOutcome Outcome { get; set; }
    public DateTimeOffset ExecutedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int? DurationMs { get; set; }
    public string TriggerSource { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Schedule Schedule { get; set; } = null!;
}
