using Arc.Shared.EfCore.Repository;
using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Models.Entities;
using Arc.Shared.Scheduler.Models.Enums;
using Arc.Shared.Scheduler.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Arc.Shared.Scheduler.Tests;

public class SchedulerServiceTests
{
    private readonly Mock<ISchedulerDbFactory> _mockFactory;
    private readonly Mock<ISchedulerUnitOfWork> _mockUow;
    private readonly Mock<IRepository<Schedule>> _mockScheduleRepo;
    private readonly Mock<IRepository<ScheduleExecution>> _mockExecRepo;
    private readonly HandlerRegistry _handlerRegistry;
    private readonly IServiceProvider _serviceProvider;
    private readonly IMemoryCache _cache;
    private readonly SchedulerOptions _options;
    private readonly Mock<Arc.Shared.Log.ILogger> _mockLogger;
    private readonly List<Schedule> _schedulesList;

    public SchedulerServiceTests()
    {
        _schedulesList = new List<Schedule>();

        _mockScheduleRepo = new Mock<IRepository<Schedule>>();
        _mockScheduleRepo.Setup(r => r.GetAll()).Returns(() => _schedulesList.AsQueryable());

        _mockExecRepo = new Mock<IRepository<ScheduleExecution>>();

        _mockUow = new Mock<ISchedulerUnitOfWork>();
        _mockUow.Setup(u => u.Schedules).Returns(_mockScheduleRepo.Object);
        _mockUow.Setup(u => u.ScheduleExecutions).Returns(_mockExecRepo.Object);

        _mockFactory = new Mock<ISchedulerDbFactory>();
        _mockFactory.Setup(f => f.BeginUnitOfWorkAsync()).ReturnsAsync(_mockUow.Object);

        _handlerRegistry = new HandlerRegistry();
        _handlerRegistry.Register<TestScheduleHandler>("test_type");

        var services = new ServiceCollection();
        services.AddTransient<TestScheduleHandler>();
        _serviceProvider = services.BuildServiceProvider();

        _cache = new MemoryCache(new MemoryCacheOptions());
        _options = new SchedulerOptions
        {
            System = "test-system",
            ReadyWindowMinutes = 5
        };
        _mockLogger = new Mock<Arc.Shared.Log.ILogger>();
    }

    private SchedulerService CreateService() => new(
        _mockFactory.Object,
        _handlerRegistry,
        _serviceProvider,
        _cache,
        _options,
        _mockLogger.Object);

    // ── CreateScheduleAsync ────────────────────────────────────

    [Fact]
    public async Task CreateScheduleAsync_SetsCorrectSystemAndIdempotencyKey()
    {
        var svc = CreateService();
        var request = new CreateScheduleRequest
        {
            Type = "invoice",
            CorrelationId = "order-99",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            Payload = new { Amount = 100 }
        };

        var result = await svc.CreateScheduleAsync(request);

        Assert.Equal("test-system", result.System);
        Assert.Equal("test-system:invoice:order-99", result.IdempotencyKey);
        _mockScheduleRepo.Verify(r => r.Insert(It.IsAny<Schedule>()), Times.Once);
        _mockUow.Verify(u => u.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateScheduleAsync_NearTermTrigger_StatusIsReady()
    {
        var svc = CreateService();
        var request = new CreateScheduleRequest
        {
            Type = "ping",
            CorrelationId = "c1",
            TriggerAt = DateTimeOffset.UtcNow.AddMinutes(2) // within 5-min window
        };

        var result = await svc.CreateScheduleAsync(request);

        Assert.Equal("Ready", result.Status);
    }

    [Fact]
    public async Task CreateScheduleAsync_FutureTrigger_StatusIsActive()
    {
        var svc = CreateService();
        var request = new CreateScheduleRequest
        {
            Type = "report",
            CorrelationId = "c2",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(2) // well beyond 5-min window
        };

        var result = await svc.CreateScheduleAsync(request);

        Assert.Equal("Active", result.Status);
    }

    [Fact]
    public async Task CreateScheduleAsync_DuplicateIdempotencyKey_ThrowsDuplicateScheduleException()
    {
        var existingId = Guid.NewGuid();
        _schedulesList.Add(new Schedule
        {
            Id = existingId,
            System = "test-system",
            Type = "dup",
            CorrelationId = "c3",
            IdempotencyKey = "test-system:dup:c3"
        });

        var svc = CreateService();
        var request = new CreateScheduleRequest
        {
            Type = "dup",
            CorrelationId = "c3",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1)
        };

        var ex = await Assert.ThrowsAsync<DuplicateScheduleException>(
            () => svc.CreateScheduleAsync(request));
        Assert.Equal(existingId, ex.ExistingId);
    }

    [Fact]
    public async Task CreateScheduleAsync_InvalidRecurrence_ThrowsArgumentException()
    {
        var svc = CreateService();
        var request = new CreateScheduleRequest
        {
            Type = "bad",
            CorrelationId = "c4",
            TriggerAt = DateTimeOffset.UtcNow.AddHours(1),
            RecurrenceExpression = "cron(* * * * *)" // not a valid rate() expression
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => svc.CreateScheduleAsync(request));
    }

    // ── CancelAsync ────────────────────────────────────────────

    [Fact]
    public async Task CancelAsync_ActiveSchedule_ReturnsTrueAndSetsCancelled()
    {
        var id = Guid.NewGuid();
        var schedule = new Schedule
        {
            Id = id,
            Status = ScheduleStatus.Active,
            System = "test-system",
            Type = "cancel_me"
        };
        _schedulesList.Add(schedule);

        var svc = CreateService();
        var result = await svc.CancelAsync(id);

        Assert.True(result);
        Assert.Equal(ScheduleStatus.Cancelled, schedule.Status);
        _mockScheduleRepo.Verify(r => r.Update(schedule), Times.Once);
    }

    [Fact]
    public async Task CancelAsync_CompletedSchedule_ReturnsFalse()
    {
        var id = Guid.NewGuid();
        _schedulesList.Add(new Schedule
        {
            Id = id,
            Status = ScheduleStatus.Completed,
            System = "test-system"
        });

        var svc = CreateService();
        Assert.False(await svc.CancelAsync(id));
    }

    [Fact]
    public async Task CancelAsync_NonExistent_ReturnsFalse()
    {
        var svc = CreateService();
        Assert.False(await svc.CancelAsync(Guid.NewGuid()));
    }

    // ── GetByIdAsync ───────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ExistingSchedule_ReturnsMappedResponse()
    {
        var id = Guid.NewGuid();
        _schedulesList.Add(new Schedule
        {
            Id = id,
            System = "sys",
            Type = "tp",
            CorrelationId = "c5",
            IdempotencyKey = "sys:tp:c5",
            Status = ScheduleStatus.Active,
            TriggerAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            Payload = "{}"
        });

        var svc = CreateService();
        var result = await svc.GetByIdAsync(id);

        Assert.NotNull(result);
        Assert.Equal(id, result!.Id);
        Assert.Equal("sys", result.System);
        Assert.Equal("tp", result.Type);
        Assert.Equal("Active", result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        var svc = CreateService();
        Assert.Null(await svc.GetByIdAsync(Guid.NewGuid()));
    }

    // ── ClaimAndProcessAsync ────────────────────────────────────

    [Fact]
    public async Task ClaimAndProcessAsync_OneShot_HandlerCalledAndStatusCompleted()
    {
        var id = Guid.NewGuid();
        var schedule = new Schedule
        {
            Id = id,
            System = "test-system",
            Type = "test_type",
            Status = ScheduleStatus.Executing,
            CorrelationId = "c6",
            Payload = "{}",
            RecurrenceExpression = null
        };
        _schedulesList.Add(schedule);

        // Mock: UoW.ExecuteSqlReturningAsync returns the schedule (we won the claim)
        _mockUow.Setup(u => u.ExecuteSqlReturningAsync<Schedule>(
            It.IsAny<string>(), It.IsAny<object[]>()))
            .ReturnsAsync(new List<Schedule> { schedule });

        var svc = CreateService();
        await svc.ClaimAndProcessAsync(id, "ReadyState", CancellationToken.None);

        _mockExecRepo.Verify(r => r.Insert(It.Is<ScheduleExecution>(
            e => e.ScheduleId == id && e.Outcome == ExecutionOutcome.Success)), Times.Once);
    }

    [Fact]
    public async Task ClaimAndProcessAsync_AlreadyClaimed_SkippedNoHandlerCall()
    {
        var id = Guid.NewGuid();

        // Mock: UoW.ExecuteSqlReturningAsync returns empty (another replica claimed it)
        _mockUow.Setup(u => u.ExecuteSqlReturningAsync<Schedule>(
            It.IsAny<string>(), It.IsAny<object[]>()))
            .ReturnsAsync(new List<Schedule>());

        var svc = CreateService();
        await svc.ClaimAndProcessAsync(id, "ReadyState", CancellationToken.None);

        _mockExecRepo.Verify(r => r.Insert(It.IsAny<ScheduleExecution>()), Times.Never);
    }

    // ── Test handler ───────────────────────────────────────────

    public class TestScheduleHandler : IScheduleHandler
    {
        public Task HandleAsync(ScheduleContext context, CancellationToken ct) => Task.CompletedTask;
    }
}
