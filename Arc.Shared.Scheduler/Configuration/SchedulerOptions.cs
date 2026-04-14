namespace Arc.Shared.Scheduler.Configuration;

public class SchedulerOptions
{
    public string System { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public int ConcurrencyLimit { get; set; } = 5;
    public int PollingIntervalSeconds { get; set; } = 30;
    public int ReadyWindowMinutes { get; set; } = 5;
    public int FallbackBatchSize { get; set; } = 50;

    /// <summary>
    /// Enable the in-process ScheduleCronService (alternative to pg_cron).
    /// Set to true when pg_cron is NOT available (local dev, non-RDS).
    /// Default: false (assumes pg_cron is handling it).
    /// Can be overridden via env var: Scheduler__EnableCronService=true
    /// </summary>
    public bool EnableCronService { get; set; } = false;
}
