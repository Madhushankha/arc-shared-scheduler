using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Models.Enums;
using Arc.Shared.Scheduler.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Arc.Shared.Scheduler.Infrastructure.BackgroundServices;

public class ReadyStateService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SchedulerOptions _options;
    private readonly SortedSet<(DateTimeOffset TriggerAt, Guid Id)> _readyQueue = new();
    private readonly object _queueLock = new();
    private readonly SemaphoreSlim _processSemaphore;
    private readonly Arc.Shared.Log.ILogger _logger;

    public ReadyStateService(
        IServiceScopeFactory scopeFactory,
        SchedulerOptions options,
        Arc.Shared.Log.ILogger logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _processSemaphore = new SemaphoreSlim(options.ConcurrencyLimit);
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInfo($"ReadyStateService started (system: {_options.System}, concurrency: {_options.ConcurrencyLimit})");

        await LoadReadySchedulesFromDbAsync(ct);
        _ = Task.Run(() => ListenForNotificationsAsync(ct), ct);
        await RunTimerLoopAsync(ct);

        _logger.LogInfo("ReadyStateService stopped");
    }

    private async Task LoadReadySchedulesFromDbAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var dbFactory = scope.ServiceProvider.GetRequiredService<ISchedulerDbFactory>();
            using var uow = await dbFactory.BeginUnitOfWorkAsync();

            var readySchedules = uow.Schedules.GetAll()
                .Where(s => s.Status == ScheduleStatus.Ready
                    && s.NextTriggerAt != null
                    && s.System == _options.System)
                .Select(s => new { s.Id, s.NextTriggerAt })
                .ToList();

            lock (_queueLock)
            {
                foreach (var s in readySchedules)
                    _readyQueue.Add((s.NextTriggerAt!.Value, s.Id));
            }

            _logger.LogInfo($"Loaded {readySchedules.Count} Ready schedule(s) into memory on startup");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to load Ready schedules on startup: {ex.Message}");
        }
    }

    private async Task ListenForNotificationsAsync(CancellationToken ct)
    {
        var backoff = TimeSpan.FromSeconds(1);
        var maxBackoff = TimeSpan.FromSeconds(30);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_options.ConnectionString);
                await conn.OpenAsync(ct);

                await using (var cmd = new NpgsqlCommand("LISTEN schedule_ready", conn))
                    await cmd.ExecuteNonQueryAsync(ct);

                _logger.LogInfo("NOTIFY listener connected to 'schedule_ready' channel");
                backoff = TimeSpan.FromSeconds(1);

                conn.Notification += (sender, args) =>
                {
                    try
                    {
                        var ids = args.Payload.Split(',', StringSplitOptions.RemoveEmptyEntries);
                        foreach (var idStr in ids)
                        {
                            if (Guid.TryParse(idStr.Trim(), out var id))
                                EnqueueFromNotify(id);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error parsing NOTIFY payload: {ex.Message}");
                    }
                };

                while (!ct.IsCancellationRequested)
                    await conn.WaitAsync(ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogWarning($"NOTIFY listener disconnected: {ex.Message}. Reconnecting in {backoff.TotalSeconds}s...");
                await Task.Delay(backoff, ct);
                backoff = TimeSpan.FromSeconds(Math.Min(backoff.TotalSeconds * 2, maxBackoff.TotalSeconds));
            }
        }
    }

    private void EnqueueFromNotify(Guid scheduleId)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbFactory = scope.ServiceProvider.GetRequiredService<ISchedulerDbFactory>();
                using var uow = await dbFactory.BeginUnitOfWorkAsync();

                var schedule = uow.Schedules.GetAll()
                    .Where(s => s.Id == scheduleId
                        && s.Status == ScheduleStatus.Ready
                        && s.NextTriggerAt != null
                        && s.System == _options.System)
                    .Select(s => new { s.Id, s.NextTriggerAt })
                    .FirstOrDefault();

                if (schedule != null)
                {
                    lock (_queueLock)
                    {
                        _readyQueue.Add((schedule.NextTriggerAt!.Value, schedule.Id));
                    }
                    _logger.LogDebug($"Enqueued schedule {scheduleId} (trigger: {schedule.NextTriggerAt})");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to enqueue schedule {scheduleId}: {ex.Message}");
            }
        });
    }

    private async Task RunTimerLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var now = DateTimeOffset.UtcNow;
                List<Guid> toFire;

                lock (_queueLock)
                {
                    toFire = _readyQueue
                        .TakeWhile(x => x.TriggerAt <= now)
                        .Select(x => x.Id)
                        .ToList();

                    foreach (var id in toFire)
                        _readyQueue.RemoveWhere(x => x.Id == id);
                }

                if (toFire.Count > 0)
                    _logger.LogInfo($"Firing {toFire.Count} due schedule(s) from ready queue");

                foreach (var id in toFire)
                {
                    await _processSemaphore.WaitAsync(ct);
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await ClaimAndProcessAsync(id, ct);
                        }
                        finally
                        {
                            _processSemaphore.Release();
                        }
                    }, ct);
                }

                await Task.Delay(1000, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Timer loop error: {ex.Message}");
                await Task.Delay(2000, ct);
            }
        }
    }

    private async Task ClaimAndProcessAsync(Guid scheduleId, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ISchedulerService>();

            // Claim + load in ONE round-trip. Returns null if another replica won.
            await service.ClaimAndProcessAsync(scheduleId, "ReadyState", ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing schedule {scheduleId}: {ex.Message}");
        }
    }
}
