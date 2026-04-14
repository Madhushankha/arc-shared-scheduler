using Arc.Shared.Scheduler;
using ILogger = Arc.Shared.Log.ILogger;

namespace Arc.Scheduler.ExampleWorker.Handlers;

public class GenerateReportHandler : IScheduleHandler
{
    private readonly ILogger _logger;

    public GenerateReportHandler(ILogger logger)
    {
        _logger = logger;
    }

    public async Task HandleAsync(ScheduleContext context, CancellationToken ct)
    {
        var payload = context.GetPayload<ReportPayload>();

        _logger.LogInfo($"[GenerateReport] Generating {payload.ReportType} report for {payload.Month} | Execution #{context.ExecutionNumber}");

        // Simulate report generation
        await Task.Delay(200, ct);

        _logger.LogInfo($"[GenerateReport] Report generated successfully");
    }
}

public class ReportPayload
{
    public string ReportType { get; set; } = string.Empty;
    public string Month { get; set; } = string.Empty;
}
