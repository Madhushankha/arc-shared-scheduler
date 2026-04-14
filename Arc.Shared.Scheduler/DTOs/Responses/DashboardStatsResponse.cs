namespace Arc.Shared.Scheduler.DTOs.Responses;

public class DashboardStatsResponse
{
    public int TotalSchedules { get; set; }
    public int Active { get; set; }
    public int Ready { get; set; }
    public int Executing { get; set; }
    public int Completed { get; set; }
    public int Cancelled { get; set; }
    public int Expired { get; set; }
    public int Failed { get; set; }
}

public class SystemStatsResponse
{
    public string System { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Active { get; set; }
    public int Completed { get; set; }
    public int Failed { get; set; }
}
