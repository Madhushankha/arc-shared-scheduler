using Arc.Shared.Scheduler.DTOs.Responses;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Models.Enums;

namespace Arc.Shared.Scheduler.Services;

public class SchedulerStatsService : ISchedulerStatsService
{
    private readonly ISchedulerDbFactory _dbFactory;

    public SchedulerStatsService(ISchedulerDbFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<DashboardStatsResponse> GetDashboardStatsAsync()
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var all = uow.Schedules.GetAll();

        return new DashboardStatsResponse
        {
            TotalSchedules = all.Count(),
            Active = all.Count(s => s.Status == ScheduleStatus.Active),
            Ready = all.Count(s => s.Status == ScheduleStatus.Ready),
            Executing = all.Count(s => s.Status == ScheduleStatus.Executing),
            Completed = all.Count(s => s.Status == ScheduleStatus.Completed),
            Cancelled = all.Count(s => s.Status == ScheduleStatus.Cancelled),
            Expired = all.Count(s => s.Status == ScheduleStatus.Expired),
            Failed = all.Count(s => s.Status == ScheduleStatus.Failed)
        };
    }

    public async Task<List<SystemStatsResponse>> GetSystemStatsAsync()
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var all = uow.Schedules.GetAll();

        return all
            .GroupBy(s => s.System)
            .Select(g => new SystemStatsResponse
            {
                System = g.Key,
                Total = g.Count(),
                Active = g.Count(s => s.Status == ScheduleStatus.Active || s.Status == ScheduleStatus.Ready),
                Completed = g.Count(s => s.Status == ScheduleStatus.Completed),
                Failed = g.Count(s => s.Status == ScheduleStatus.Failed || s.Status == ScheduleStatus.Expired)
            })
            .ToList();
    }

    public async Task<List<ScheduleExecutionResponse>> GetRecentExecutionsAsync(int count = 20)
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        return uow.ScheduleExecutions.GetAll()
            .OrderByDescending(e => e.ExecutedAt)
            .Take(count)
            .Select(e => new ScheduleExecutionResponse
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
            })
            .ToList();
    }

    public async Task<List<string>> GetDistinctSystemsAsync()
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        return uow.Schedules.GetAll()
            .Select(s => s.System)
            .Distinct()
            .OrderBy(s => s)
            .ToList();
    }

    public async Task<List<string>> GetDistinctTypesAsync(string? system = null)
    {
        using var uow = await _dbFactory.BeginUnitOfWorkAsync();
        var query = uow.Schedules.GetAll();
        if (!string.IsNullOrEmpty(system))
            query = query.Where(s => s.System == system);

        return query
            .Select(s => s.Type)
            .Distinct()
            .OrderBy(t => t)
            .ToList();
    }
}
