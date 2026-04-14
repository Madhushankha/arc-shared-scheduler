using Arc.Shared.Scheduler;
using ILogger = Arc.Shared.Log.ILogger;

namespace Arc.Scheduler.ExampleWorker.Handlers;

public class SendEmailHandler : IScheduleHandler
{
    private readonly ILogger _logger;

    public SendEmailHandler(ILogger logger)
    {
        _logger = logger;
    }

    public async Task HandleAsync(ScheduleContext context, CancellationToken ct)
    {
        var payload = context.GetPayload<EmailPayload>();

        _logger.LogInfo($"[SendEmail] Sending email to {payload.To} | Subject: {payload.Subject} | CorrelationId: {context.CorrelationId}");

        // Simulate sending
        await Task.Delay(100, ct);

        _logger.LogInfo($"[SendEmail] Email sent successfully to {payload.To}");
    }
}

public class EmailPayload
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
