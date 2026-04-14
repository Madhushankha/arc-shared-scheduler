using Arc.Scheduler.ExampleWorker;
using Arc.Scheduler.ExampleWorker.Handlers;
using Arc.Shared.Log;
using Arc.Shared.Log.Enums;
using Arc.Shared.Scheduler.Configuration;
using Serilog;

var builder = Host.CreateDefaultBuilder(args);

builder.UseSerilog();

builder.ConfigureServices((context, services) =>
{
    // ============================================================
    // 1. LOGGER — Arc.Shared.Logger (required)
    // ============================================================
    InitializeLogger.Init(new LoggerModel
    {
        LoggerType = LoggerType.CloudWatchLog,
        ServiceName = "Arc.Scheduler.ExampleWorker"
    });
    services.AddSingleton<Arc.Shared.Log.ILogger, Arc.Shared.Log.Logger>();

    // ============================================================
    // 2. ARC SCHEDULER — Core registration (required)
    //    This registers: DbContext, UoW, Factory, BackgroundServices,
    //    MemoryCache, Validators. Runs DB migration on startup.
    //
    //    Change "System" to your service name (eds, dds, billing)
    // ============================================================
    services.AddArcScheduler(opts =>
    {
        opts.System = "example";                            // Your system: "eds", "dds", etc.
        opts.ConnectionString = context.Configuration.GetConnectionString("SchedulerDb")!;
        opts.ConcurrencyLimit = 5;
        opts.PollingIntervalSeconds = 30;
        opts.ReadyWindowMinutes = 5;
        opts.FallbackBatchSize = 50;
        opts.EnableCronService = false;                  // true if pg_cron is NOT available
    });

    // ============================================================
    // 3. HANDLERS — Register your IScheduleHandler implementations
    //    One line per schedule type your service handles.
    // ============================================================
    services.AddScheduleHandler<SendEmailHandler>("send_email");
    services.AddScheduleHandler<GenerateReportHandler>("generate_report");
    services.AddScheduleHandler<HealthCheckHandler>("health_check");
    services.AddScheduleHandler<AuditLogHandler>("audit_log");

    // ============================================================
    // 4. SEED DATA — Creates test schedules on startup (remove in production)
    //    Seeds: one-shot, recurring, cancellation, expiry scenarios
    //    Results visible in: SELECT * FROM schedule_audit_log ORDER BY recorded_at;
    // ============================================================
    services.AddHostedService<SeedDataService>();
});

// ============================================================
// BUILD & RUN — This is a Worker Service (no HTTP, no controllers)
// The 3-layer scheduling runs as BackgroundServices:
//   - SchedulerStartupHostedService (migration + handler registration)
//   - ReadyStateService (LISTEN/NOTIFY + 1s timer)
//   - FallbackPollingService (30s polling safety net)
// ============================================================
var host = builder.Build();
await host.RunAsync();

// ============================================================
// SUMMARY — What you need in ANY worker service:
//
// 1. Project reference: Arc.Shared.Scheduler
// 2. appsettings.json: add ConnectionStrings.SchedulerDb
// 3. Program.cs:
//      services.AddArcScheduler(opts => { ... });
//      services.AddScheduleHandler<MyHandler>("my_type");
// 4. Create handler classes implementing IScheduleHandler
//
// OPTIONAL — If you also want REST API endpoints:
//   Use WebApplication.CreateBuilder instead of Host.CreateDefaultBuilder
//   Add: services.AddControllers().AddArcSchedulerApi();
//   Add: app.MapControllers();
// ============================================================
