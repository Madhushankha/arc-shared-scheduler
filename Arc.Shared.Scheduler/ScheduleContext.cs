using System.Text.Json;

namespace Arc.Shared.Scheduler;

/// <summary>
/// Context passed to IScheduleHandler when a schedule fires.
/// Contains the schedule metadata and payload.
/// </summary>
public class ScheduleContext
{
    public Guid ScheduleId { get; init; }
    public string System { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string CorrelationId { get; init; } = string.Empty;
    public string Payload { get; init; } = "{}";
    public int ExecutionNumber { get; init; }
    public DateTimeOffset FiredAt { get; init; }

    /// <summary>
    /// Deserialize the payload JSON into a strongly-typed object.
    /// </summary>
    public T GetPayload<T>() => JsonSerializer.Deserialize<T>(Payload)!;
}
