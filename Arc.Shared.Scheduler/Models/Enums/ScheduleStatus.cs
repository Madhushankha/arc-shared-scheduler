namespace Arc.Shared.Scheduler.Models.Enums;

public enum ScheduleStatus
{
    Pending = 0,
    Active = 1,
    Executing = 2,
    Completed = 3,
    Expired = 4,
    Cancelled = 5,
    Failed = 6,
    Ready = 7
}
