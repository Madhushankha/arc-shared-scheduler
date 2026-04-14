namespace Arc.Shared.Scheduler;

/// <summary>
/// Implement this interface to handle scheduled events in-process.
/// Register with: services.AddScheduleHandler&lt;MyHandler&gt;("my_type");
/// </summary>
public interface IScheduleHandler
{
    Task HandleAsync(ScheduleContext context, CancellationToken ct);
}
