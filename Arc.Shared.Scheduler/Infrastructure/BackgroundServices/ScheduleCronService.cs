using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Models.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Arc.Shared.Scheduler.Infrastructure.BackgroundServices;

/// <summary>
/// Alternative to pg_cron Layer 1.
/// Use this when pg_cron is NOT available (local dev, non-RDS PostgreSQL).
///
/// Does two things on a loop:
///   1. Promotes Active → Ready (every 60 seconds) — same as promote_to_ready()
///   2. Recovers stuck Executing schedules (every 5 minutes) — same as recover_stuck_schedules()
///
/// Register with: services.AddArcSchedulerPromotion();
/// Do NOT use this AND pg_cron at the same time — pick one.
/// </summary>
public class ScheduleCronService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SchedulerOptions _options;
    private readonly Arc.Shared.Log.ILogger _logger;
    private int _cycleCount;

    public ScheduleCronService(
        IServiceScopeFactory scopeFactory,
        SchedulerOptions options,
        Arc.Shared.Log.ILogger logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        // Wait for migration to complete (it may auto-enable this service)
        await Task.Delay(5000, ct);

        if (!_options.EnableCronService)
        {
            _logger.LogInfo("ScheduleCronService skipped — pg_cron is handling promotion");
            return;
        }

        _logger.LogInfo($"ScheduleCronService started (system: {_options.System}) — alternative to pg_cron");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                // Promote Active → Ready (every cycle = 60s)
                var promoted = await PromoteToReadyAsync(ct);
                if (promoted > 0)
                    _logger.LogInfo($"[ScheduleCron] Promoted {promoted} schedule(s) to Ready");

                // Recover stuck (every 5th cycle = ~5 minutes)
                _cycleCount++;
                if (_cycleCount % 5 == 0)
                {
                    var recovered = await RecoverStuckAsync(ct);
                    if (recovered > 0)
                        _logger.LogInfo($"[ScheduleCron] Recovered {recovered} stuck schedule(s)");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"ScheduleCronService error: {ex.Message}");
                await Task.Delay(5000, ct);
            }
        }

        _logger.LogInfo("ScheduleCronService stopped");
    }

    private async Task<int> PromoteToReadyAsync(CancellationToken ct)
    {
        await using var conn = new NpgsqlConnection(_options.ConnectionString);
        await conn.OpenAsync(ct);

        await using var cmd = new NpgsqlCommand("SELECT promote_to_ready()", conn);
        var result = await cmd.ExecuteScalarAsync(ct);
        return result is int count ? count : 0;
    }

    private async Task<int> RecoverStuckAsync(CancellationToken ct)
    {
        await using var conn = new NpgsqlConnection(_options.ConnectionString);
        await conn.OpenAsync(ct);

        await using var cmd = new NpgsqlCommand("SELECT recover_stuck_schedules()", conn);
        var result = await cmd.ExecuteScalarAsync(ct);
        return result is int count ? count : 0;
    }
}
