using Arc.Shared.Scheduler.DTOs.Responses;

namespace Arc.Shared.Scheduler.Services;

public interface ISchedulerStatsService
{
    Task<DashboardStatsResponse> GetDashboardStatsAsync();
    Task<List<SystemStatsResponse>> GetSystemStatsAsync();
    Task<List<ScheduleExecutionResponse>> GetRecentExecutionsAsync(int count = 20);
    Task<List<string>> GetDistinctSystemsAsync();
    Task<List<string>> GetDistinctTypesAsync(string? system = null);
}
