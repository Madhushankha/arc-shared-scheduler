using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.DTOs.Responses;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Models.Entities;
using Arc.Shared.Scheduler.Models.Enums;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace Arc.Shared.Scheduler.Services;

public class SchedulerService : ISchedulerService
{
    private readonly ISchedulerDbFactory _dbFactory;
    private readonly HandlerRegistry _handlerRegistry;
    private readonly IServiceProvider _serviceProvider;
    private readonly IMemoryCache _cache;
    private readonly SchedulerOptions _options;
    private readonly Arc.Shared.Log.ILogger _logger;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(10);

    public SchedulerService(
        ISchedulerDbFactory dbFactory,
        HandlerRegistry handlerRegistry,
        IServiceProvider serviceProvider,
        IMemoryCache cache,
        SchedulerOptions options,
        Arc.Shared.Log.ILogger logger)
    {
        _dbFactory = dbFactory;
        _handlerRegistry = handlerRegistry;
        _serviceProvider = serviceProvider;
        _cache = cache;
        _options = options;
        _logger = logger;
    }

    public async Task<ScheduleResponse> CreateScheduleAsync(CreateScheduleRequest request)
    {
        var system = !string.IsNullOrEmpty(request.System) ? request.System : _options.System;
        var idempotencyKey = request.IdempotencyKey ?? $"{system}:{request.Type}:{request.CorrelationId}";

        using var uow = await _dbFactory.BeginUnitOfWorkAsync();

        var existing = uow.Schedules.GetAll()
            .FirstOrDefault(s => s.IdempotencyKey == idempotencyKey);
        if (existing != null)
            throw new DuplicateScheduleException(existing.Id, idempotencyKey);

        if (!RecurrenceParser.IsValid(request.RecurrenceExpression))
            throw new ArgumentException($"Invalid recurrence expression: {request.RecurrenceExpression}");

        var now = DateTimeOffset.UtcNow;
        var readyWindow = TimeSpan.FromMinutes(_options.ReadyWindowMinutes);
        var isNearTerm = request.TriggerAt <= now.Add(readyWindow);

        var schedule = new Schedule
        {
            Id = Guid.NewGuid(),
            System = system,
            Type = request.Type,
            Status = isNearTerm ? ScheduleStatus.Ready : ScheduleStatus.Active,
            CorrelationId = request.CorrelationId,
            IdempotencyKey = idempotencyKey,
            Payload = JsonSerializer.Serialize(request.Payload),
            TriggerAt = request.TriggerAt,
            ExpiresAt = request.ExpiresAt,
            RecurrenceExpression = request.RecurrenceExpression,
            MaxRetries = request.MaxRetries,
            NextTriggerAt = request.TriggerAt,
            CreatedAt = now,
            UpdatedAt = now
        };

        uow.Schedules.Insert(schedule);
        await uow.SaveAsync();

        _logger.LogInfo($"Schedule created: {schedule.Id} system={schedule.System} type={schedule.Type} status={schedule.Status} nextTrigger={schedule.NextTriggerAt}");
        return MapToResponse(schedule);
    }

    public async Task<ScheduleResponse?> GetByIdAsync(Guid id)
    {
        var cacheKey = $"schedule:{id}";
        if (_cache.TryGetValue(cacheKey, out ScheduleResponse? cached))
            return cached;

        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var schedule = uow.Schedules.GetAll().FirstOrDefault(s => s.Id == id);
        if (schedule == null) return null;

        var response = MapToResponse(schedule);
        _cache.Set(cacheKey, response, CacheTtl);
        return response;
    }

    public async Task<PagedResponse<ScheduleResponse>> QueryAsync(
        string system, string? type, string? status, string? correlationId, int page, int pageSize)
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var query = uow.Schedules.GetAll().Where(s => s.System == system);

        if (!string.IsNullOrEmpty(type))
            query = query.Where(s => s.Type == type);
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<ScheduleStatus>(status, true, out var st))
            query = query.Where(s => s.Status == st);
        if (!string.IsNullOrEmpty(correlationId))
            query = query.Where(s => s.CorrelationId == correlationId);

        var totalCount = query.Count();
        var items = query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResponse<ScheduleResponse>
        {
            Items = items.Select(MapToResponse).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        };
    }

    public async Task<bool> CancelAsync(Guid id)
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var schedule = uow.Schedules.GetAll().FirstOrDefault(s => s.Id == id);
        if (schedule == null) return false;

        if (schedule.Status is ScheduleStatus.Completed or ScheduleStatus.Expired
            or ScheduleStatus.Cancelled or ScheduleStatus.Failed)
            return false;

        schedule.Status = ScheduleStatus.Cancelled;
        schedule.NextTriggerAt = null;
        schedule.UpdatedAt = DateTimeOffset.UtcNow;
        schedule.Version++;
        uow.Schedules.Update(schedule);

        uow.ScheduleExecutions.Insert(new ScheduleExecution
        {
            Id = Guid.NewGuid(),
            ScheduleId = id,
            ExecutionNumber = schedule.RetryCount + 1,
            Outcome = ExecutionOutcome.Success,
            ExecutedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow,
            TriggerSource = "Manual",
            CreatedAt = DateTimeOffset.UtcNow
        });

        await uow.SaveAsync();
        _cache.Remove($"schedule:{id}");

        _logger.LogInfo($"Schedule cancelled: {id}");
        return true;
    }

    public async Task<ScheduleResponse?> ManualTriggerAsync(Guid id, string? reason)
    {
        await ClaimAndProcessAsync(id, "Manual", CancellationToken.None);
        return await GetByIdAsync(id);
    }

    public async Task<List<ScheduleExecutionResponse>> GetHistoryAsync(Guid id)
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var executions = uow.ScheduleExecutions.GetAll()
            .Where(e => e.ScheduleId == id)
            .OrderBy(e => e.ExecutionNumber)
            .ToList();

        return executions.Select(e => new ScheduleExecutionResponse
        {
            Id = e.Id,
            ScheduleId = e.ScheduleId,
            ExecutionNumber = e.ExecutionNumber,
            Outcome = e.Outcome.ToString(),
            ExecutedAt = e.ExecutedAt,
            CompletedAt = e.CompletedAt,
            DurationMs = e.DurationMs,
            TriggerSource = e.TriggerSource,
            ErrorMessage = e.ErrorMessage
        }).ToList();
    }

    /// <summary>
    /// Claim + load + process — single method for ALL execution paths.
    /// Uses UoW.ExecuteSqlReturningAsync — mockable for unit tests.
    /// Round-trips: claim+load(1) → handler runs → final update+execution(1) = 2 total
    /// </summary>
    public async Task ClaimAndProcessAsync(Guid scheduleId, string triggerSource, CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Round-trip 1: Claim + load full row in ONE call (via UoW → EF Core FromSqlRaw + AsNoTracking)
        using var claimUow = await _dbFactory.BeginUnitOfWorkAsync();
        var results = await claimUow.ExecuteSqlReturningAsync<Schedule>(
            "SELECT * FROM claim_schedule({0})", scheduleId);
        var schedule = results.FirstOrDefault();
        if (schedule == null)
            return; // Another replica claimed it — no wasted work

        // Status is already Executing (claim_schedule set it). Skip the redundant update.
        var now = DateTimeOffset.UtcNow;
        var isOneShot = string.IsNullOrEmpty(schedule.RecurrenceExpression);
        var outcome = Models.Enums.ExecutionOutcome.Success;
        string? errorMessage = null;

        // Execute handler in-process
        try
        {
            var handler = _handlerRegistry.Resolve(_serviceProvider, schedule.Type);
            if (handler != null)
            {
                var context = new ScheduleContext
                {
                    ScheduleId = schedule.Id,
                    System = schedule.System,
                    Type = schedule.Type,
                    CorrelationId = schedule.CorrelationId,
                    Payload = schedule.Payload,
                    ExecutionNumber = schedule.RetryCount > 0 ? schedule.RetryCount : 1,
                    FiredAt = now
                };
                await handler.HandleAsync(context, ct);
            }
            else
            {
                _logger.LogWarning($"No handler registered for type '{schedule.Type}'");
            }
        }
        catch (Exception ex)
        {
            outcome = Models.Enums.ExecutionOutcome.Error;
            errorMessage = ex.Message;
            _logger.LogError(ex, $"Handler error for schedule {scheduleId}: {ex.Message}");
        }

        // Determine final status
        if (outcome == Models.Enums.ExecutionOutcome.Success)
        {
            if (isOneShot)
            {
                schedule.Status = Models.Enums.ScheduleStatus.Completed;
                schedule.NextTriggerAt = null;
            }
            else
            {
                schedule.RetryCount++;
                var maxReached = schedule.RetryCount >= schedule.MaxRetries;
                var expired = schedule.ExpiresAt.HasValue && now >= schedule.ExpiresAt;

                if (maxReached || expired)
                {
                    schedule.Status = Models.Enums.ScheduleStatus.Expired;
                    schedule.NextTriggerAt = null;
                    outcome = Models.Enums.ExecutionOutcome.Expired;
                }
                else
                {
                    var readyWindow = TimeSpan.FromMinutes(_options.ReadyWindowMinutes);
                    var nextTrigger = RecurrenceParser.CalculateNextTrigger(schedule.RecurrenceExpression, now);
                    schedule.NextTriggerAt = nextTrigger;
                    schedule.Status = (nextTrigger.HasValue && nextTrigger.Value <= now.Add(readyWindow))
                        ? Models.Enums.ScheduleStatus.Ready
                        : Models.Enums.ScheduleStatus.Active;
                }
            }
        }
        else
        {
            schedule.Status = Models.Enums.ScheduleStatus.Active;
        }

        sw.Stop();

        // Round-trip 2: Final status update + execution record (one SaveAsync)
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var dbSchedule = uow.Schedules.GetAll().FirstOrDefault(s => s.Id == scheduleId);
        if (dbSchedule != null)
        {
            dbSchedule.Status = schedule.Status;
            dbSchedule.RetryCount = schedule.RetryCount;
            dbSchedule.NextTriggerAt = schedule.NextTriggerAt;
            dbSchedule.LastFiredAt = now;
            dbSchedule.Version++;
            dbSchedule.UpdatedAt = DateTimeOffset.UtcNow;
            uow.Schedules.Update(dbSchedule);
        }

        uow.ScheduleExecutions.Insert(new Models.Entities.ScheduleExecution
        {
            Id = Guid.NewGuid(),
            ScheduleId = scheduleId,
            ExecutionNumber = schedule.RetryCount > 0 ? schedule.RetryCount : 1,
            Outcome = outcome,
            ExecutedAt = now,
            CompletedAt = DateTimeOffset.UtcNow,
            DurationMs = (int)sw.ElapsedMilliseconds,
            TriggerSource = triggerSource,
            ErrorMessage = errorMessage,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await uow.SaveAsync();

        _cache.Remove($"schedule:{scheduleId}");
        _logger.LogInfo($"Schedule {scheduleId} claimed+processed: {schedule.Status} (source: {triggerSource}, next: {schedule.NextTriggerAt})");
    }

    private static ScheduleResponse MapToResponse(Schedule s) => new()
    {
        Id = s.Id,
        System = s.System,
        Type = s.Type,
        Status = s.Status.ToString(),
        CorrelationId = s.CorrelationId,
        IdempotencyKey = s.IdempotencyKey,
        TriggerAt = s.TriggerAt,
        ExpiresAt = s.ExpiresAt,
        RecurrenceExpression = s.RecurrenceExpression,
        RetryCount = s.RetryCount,
        MaxRetries = s.MaxRetries,
        Payload = s.Payload,
        NextTriggerAt = s.NextTriggerAt,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
