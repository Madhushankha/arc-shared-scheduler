using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Models.Enums;
using Arc.Shared.Scheduler.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Arc.Shared.Scheduler.Infrastructure.BackgroundServices;

public class FallbackPollingService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SchedulerOptions _options;
    private readonly SemaphoreSlim _semaphore;
    private readonly Arc.Shared.Log.ILogger _logger;

    public FallbackPollingService(
        IServiceScopeFactory scopeFactory,
        SchedulerOptions options,
        Arc.Shared.Log.ILogger logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _semaphore = new SemaphoreSlim(options.ConcurrencyLimit);
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInfo($"FallbackPollingService started (system: {_options.System}, interval: {_options.PollingIntervalSeconds}s, batch: {_options.FallbackBatchSize})");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var count = await PollAndProcessAsync(ct);

                if (count >= _options.FallbackBatchSize)
                    continue;

                await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Fallback polling error: {ex.Message}");
                await Task.Delay(5000, ct);
            }
        }

        _logger.LogInfo("FallbackPollingService stopped");
    }

    private async Task<int> PollAndProcessAsync(CancellationToken ct)
    {
        List<Guid> claimedIds;

        using (var scope = _scopeFactory.CreateScope())
        {
            var dbFactory = scope.ServiceProvider.GetRequiredService<ISchedulerDbFactory>();
            using var uow = await dbFactory.BeginUnitOfWorkAsync();

            var now = DateTimeOffset.UtcNow;
            claimedIds = uow.Schedules.GetAll()
                .Where(s => (s.Status == ScheduleStatus.Active || s.Status == ScheduleStatus.Ready)
                            && s.NextTriggerAt != null
                            && s.NextTriggerAt <= now
                            && s.System == _options.System)
                .OrderBy(s => s.NextTriggerAt)
                .Take(_options.FallbackBatchSize)
                .Select(s => s.Id)
                .ToList();
        }

        if (claimedIds.Count == 0)
            return 0;

        _logger.LogInfo($"[Fallback] Claimed {claimedIds.Count} overdue schedule(s)");

        var tasks = claimedIds.Select(async id =>
        {
            await _semaphore.WaitAsync(ct);
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ISchedulerService>();
                await service.ClaimAndProcessAsync(id, "Fallback", ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[Fallback] Error processing {id}: {ex.Message}");
            }
            finally
            {
                _semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);
        return claimedIds.Count;
    }
}
