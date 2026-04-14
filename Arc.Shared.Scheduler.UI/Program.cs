using Arc.Shared.Log;
using Arc.Shared.Log.Enums;
using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.UI.Components;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

InitializeLogger.Init(new LoggerModel
{
    LoggerType = LoggerType.Serilog,
    ServiceName = "Arc.Scheduler.UI",
    SeriLogSettingsJsonFileName = "appsettings.json"
});
builder.Host.UseSerilog();
builder.Services.AddSingleton<Arc.Shared.Log.ILogger, Arc.Shared.Log.Logger>();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

builder.Services.AddArcScheduler(opts =>
{
    opts.System = "ui";
    opts.ConnectionString = builder.Configuration.GetConnectionString("SchedulerDb")!;
});

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
