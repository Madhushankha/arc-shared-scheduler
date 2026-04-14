using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.DTOs.Responses;

namespace Arc.Shared.Scheduler.Services;

public interface ISchedulerService
{
    Task<ScheduleResponse> CreateScheduleAsync(CreateScheduleRequest request);
    Task<ScheduleResponse?> GetByIdAsync(Guid id);
    Task<PagedResponse<ScheduleResponse>> QueryAsync(string system, string? type, string? status, string? correlationId, int page, int pageSize);
    Task<bool> CancelAsync(Guid id);
    Task<ScheduleResponse?> ManualTriggerAsync(Guid id, string? reason);
    Task<List<ScheduleExecutionResponse>> GetHistoryAsync(Guid id);
    Task ClaimAndProcessAsync(Guid scheduleId, string triggerSource, CancellationToken ct);
}
