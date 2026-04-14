using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Arc.Shared.Scheduler.IntegrationTests;

[Collection("Postgres")]
public class ScheduleCreationIntegrationTests
{
    private readonly PostgresFixture _fixture;

    public ScheduleCreationIntegrationTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private SchedulerService CreateService(string system = "test-system")
    {
        var options = _fixture.CreateOptions(system);
        var dbFactory = new SchedulerDbFactory(options, new NullLogger());
        var registry = new HandlerRegistry();
        var services = new ServiceCollection().BuildServiceProvider();
        var cache = new MemoryCache(new MemoryCacheOptions());
        return new SchedulerService(dbFactory, registry, services, cache, options, new NullLogger());
    }

    [Fact]
    public async Task CreateSchedule_Persists_In_Database()
    {
        var service = CreateService();
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "test-type",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            Payload = new { key = "value" },
            IdempotencyKey = $"idem-{Guid.NewGuid()}"
        };

        var result = await service.CreateScheduleAsync(request);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("test-system", result.System);
        Assert.Equal("test-type", result.Type);
        Assert.Equal(request.CorrelationId, result.CorrelationId);
        Assert.Equal(request.IdempotencyKey, result.IdempotencyKey);

        // Verify it can be retrieved
        var fetched = await service.GetByIdAsync(result.Id);
        Assert.NotNull(fetched);
        Assert.Equal(result.Id, fetched.Id);
    }

    [Fact]
    public async Task CreateSchedule_SameIdempotencyKey_Throws_DuplicateScheduleException()
    {
        var service = CreateService();
        var idempotencyKey = $"dup-{Guid.NewGuid()}";
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "dup-test",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            IdempotencyKey = idempotencyKey
        };

        await service.CreateScheduleAsync(request);

        await Assert.ThrowsAsync<DuplicateScheduleException>(
            () => service.CreateScheduleAsync(request));
    }

    [Fact]
    public async Task CreateSchedule_SystemIsolation_QueryReturnsEmpty()
    {
        var edsService = CreateService("eds");
        var ddsService = CreateService("dds");

        var request = new CreateScheduleRequest
        {
            System = "eds",
            Type = "isolation-test",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            IdempotencyKey = $"iso-{Guid.NewGuid()}"
        };

        await edsService.CreateScheduleAsync(request);

        var ddsResults = await ddsService.QueryAsync("dds", "isolation-test", null, null, 1, 50);
        Assert.Empty(ddsResults.Items);

        var edsResults = await edsService.QueryAsync("eds", "isolation-test", null, null, 1, 50);
        Assert.NotEmpty(edsResults.Items);
    }

    [Fact]
    public async Task CreateSchedule_NearTerm_StatusIsReady()
    {
        var service = CreateService();
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "near-term",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(2), // within 5-min ready window
            IdempotencyKey = $"near-{Guid.NewGuid()}"
        };

        var result = await service.CreateScheduleAsync(request);

        Assert.Equal("Ready", result.Status);
    }

    [Fact]
    public async Task CreateSchedule_FarFuture_StatusIsActive()
    {
        var service = CreateService();
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "far-future",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(2), // well beyond 5-min ready window
            IdempotencyKey = $"far-{Guid.NewGuid()}"
        };

        var result = await service.CreateScheduleAsync(request);

        Assert.Equal("Active", result.Status);
    }

    [Fact]
    public async Task CreateSchedule_WithRecurrence_HasRecurrenceExpression()
    {
        var service = CreateService();
        var request = new CreateScheduleRequest
        {
            System = "test-system",
            Type = "recurring",
            CorrelationId = $"corr-{Guid.NewGuid()}",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            RecurrenceExpression = "rate(30 minutes)",
            MaxRetries = 10,
            IdempotencyKey = $"rec-{Guid.NewGuid()}"
        };

        var result = await service.CreateScheduleAsync(request);

        Assert.Equal("rate(30 minutes)", result.RecurrenceExpression);
        Assert.Equal(10, result.MaxRetries);
    }
}
