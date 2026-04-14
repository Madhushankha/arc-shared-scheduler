using Arc.Shared.Scheduler;
using ILogger = Arc.Shared.Log.ILogger;

namespace Arc.Scheduler.ExampleWorker.Handlers;

public class HealthCheckHandler : IScheduleHandler
{
    private readonly ILogger _logger;

    public HealthCheckHandler(ILogger logger)
    {
        _logger = logger;
    }

    public async Task HandleAsync(ScheduleContext context, CancellationToken ct)
    {
        _logger.LogInfo($"[HealthCheck] Running health check #{context.ExecutionNumber} | System: {context.System}");

        // Simulate health check
        await Task.Delay(50, ct);

        _logger.LogInfo($"[HealthCheck] All systems healthy");
    }
}
