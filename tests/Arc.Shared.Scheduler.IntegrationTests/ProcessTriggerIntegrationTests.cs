using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Arc.Shared.Scheduler.IntegrationTests;

public class TestHandler : IScheduleHandler
{
    public List<ScheduleContext> ReceivedContexts { get; } = [];

    public Task HandleAsync(ScheduleContext context, CancellationToken ct)
    {
        ReceivedContexts.Add(context);
        return Task.CompletedTask;
    }
}

public class FailingHandler : IScheduleHandler
{
    public Task HandleAsync(ScheduleContext context, CancellationToken ct)
    {
        throw new InvalidOperationException("Handler intentionally failed");
    }
}

[Collection("Postgres")]
public class ProcessTriggerIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public ProcessTriggerIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private (SchedulerService service, TestHandler handler) CreateServiceWithHandler(string type = "test-handler")
    {
        var options = _fixture.CreateOptions();
        var dbFactory = new SchedulerDbFactory(options, new NullLogger());
        var registry = new HandlerRegistry();
        var handler = new TestHandler();

        var services = new ServiceCollection();
        services.AddSingleton(handler);
        registry.Register(type, typeof(TestHandler));

        var provider = services.BuildServiceProvider();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new SchedulerService(dbFactory, registry, provider, cache, options, new NullLogger());

        return (service, handler);
    }

    private SchedulerService CreateServiceWithFailingHandler(string type = "failing-handler")
    {
        var options = _fixture.CreateOptions();
        var dbFactory = new SchedulerDbFactory(options, new NullLogger());
        var registry = new HandlerRegistry();
        var handler = new FailingHandler();

        var services = new ServiceCollection();
        services.AddSingleton(handler);
        registry.Register(type, typeof(FailingHandler));

        var provider = services.BuildServiceProvider();
        var cache = new MemoryCache(new MemoryCacheOptions());
        return new SchedulerService(dbFactory, registry, provider, cache, options, new NullLogger());
    }

    [Fact]
    public async Task OneShot_Process_CompletesSchedule()
    {
        var (service, handler) = CreateServiceWithHandler();

        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "test-handler",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(1),
            IdempotencyKey = $"oneshot-{Guid.NewGuid()}"
        };

        var created = await service.CreateScheduleAsync(request);
        await service.ClaimAndProcessAsync(created.Id, "Test", CancellationToken.None);

        var result = await service.GetByIdAsync(created.Id);
        Assert.NotNull(result);
        Assert.Equal("Completed", result.Status);
        Assert.Null(result.NextTriggerAt);
    }

    [Fact]
    public async Task OneShot_Process_RecordsExecution()
    {
        var (service, _) = CreateServiceWithHandler();

        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "test-handler",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(1),
            IdempotencyKey = $"exec-{Guid.NewGuid()}"
        };

        var created = await service.CreateScheduleAsync(request);
        await service.ClaimAndProcessAsync(created.Id, "Test", CancellationToken.None);

        var history = await service.GetHistoryAsync(created.Id);
        Assert.Single(history);
        Assert.Equal("Success", history[0].Outcome);
        Assert.Equal("Test", history[0].TriggerSource);
        Assert.NotNull(history[0].DurationMs);
    }

    [Fact]
    public async Task Recurring_Process_RemainsActiveWithNextTrigger()
    {
        var (service, _) = CreateServiceWithHandler("recurring-handler");
        var registry = new HandlerRegistry();
        registry.Register("recurring-handler", typeof(TestHandler));

        // Create a new service with the recurring handler
        var (recurService, _) = CreateServiceWithHandler("recurring-handler");

        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "recurring-handler",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(1),
            RecurrenceExpression = "rate(30 minutes)",
            MaxRetries = 10,
            IdempotencyKey = $"recur-{Guid.NewGuid()}"
        };

        var created = await recurService.CreateScheduleAsync(request);
        await recurService.ClaimAndProcessAsync(created.Id, "Test", CancellationToken.None);

        var result = await recurService.GetByIdAsync(created.Id);
        Assert.NotNull(result);
        // After processing, recurring schedule should be Active or Ready, not Completed
        Assert.True(result.Status == "Active" || result.Status == "Ready",
            $"Expected Active or Ready but got {result.Status}");
        Assert.NotNull(result.NextTriggerAt);
    }

    [Fact]
    public async Task Recurring_Process_RecordsExecution()
    {
        var (service, _) = CreateServiceWithHandler("recurring-exec");
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "recurring-exec",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(1),
            RecurrenceExpression = "rate(1 hour)",
            MaxRetries = 5,
            IdempotencyKey = $"recur-exec-{Guid.NewGuid()}"
        };

        var created = await service.CreateScheduleAsync(request);
        await service.ClaimAndProcessAsync(created.Id, "Test", CancellationToken.None);

        var history = await service.GetHistoryAsync(created.Id);
        Assert.Single(history);
        Assert.Equal("Success", history[0].Outcome);
    }

    [Fact]
    public async Task Handler_ReceivesCorrectPayload()
    {
        var (service, handler) = CreateServiceWithHandler("payload-test");
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "payload-test",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(1),
            Payload = new { message = "hello", count = 42 },
            IdempotencyKey = $"payload-{Guid.NewGuid()}"
        };

        var created = await service.CreateScheduleAsync(request);
        await service.ClaimAndProcessAsync(created.Id, "Test", CancellationToken.None);

        Assert.Single(handler.ReceivedContexts);
        var ctx = handler.ReceivedContexts[0];
        Assert.Equal(created.Id, ctx.ScheduleId);
        Assert.Equal("test-system", ctx.System);
        Assert.Equal("payload-test", ctx.Type);
        Assert.Contains("hello", ctx.Payload);
        Assert.Contains("42", ctx.Payload);
    }

    [Fact]
    public async Task HandlerError_RecordsErrorExecution()
    {
        var service = CreateServiceWithFailingHandler("err-handler");
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "err-handler",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(1),
            IdempotencyKey = $"err-{Guid.NewGuid()}"
        };

        var created = await service.CreateScheduleAsync(request);
        await service.ClaimAndProcessAsync(created.Id, "Test", CancellationToken.None);

        var history = await service.GetHistoryAsync(created.Id);
        Assert.Single(history);
        Assert.Equal("Error", history[0].Outcome);
        Assert.Contains("intentionally failed", history[0].ErrorMessage);

        // On error, schedule should be Active (for retry)
        var result = await service.GetByIdAsync(created.Id);
        Assert.NotNull(result);
        Assert.Equal("Active", result.Status);
    }

    [Fact]
    public async Task CancelSchedule_SetsStatusToCancelled()
    {
        var (service, _) = CreateServiceWithHandler("cancel-test");
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "cancel-test",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            IdempotencyKey = $"cancel-{Guid.NewGuid()}"
        };

        var created = await service.CreateScheduleAsync(request);
        var cancelled = await service.CancelAsync(created.Id);

        Assert.True(cancelled);
        var result = await service.GetByIdAsync(created.Id);
        Assert.NotNull(result);
        Assert.Equal("Cancelled", result.Status);
        Assert.Null(result.NextTriggerAt);
    }
}
