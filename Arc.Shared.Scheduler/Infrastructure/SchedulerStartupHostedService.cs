using Arc.Shared.Scheduler.Configuration;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Arc.Shared.Scheduler.Infrastructure;

/// <summary>
/// Runs on startup to: apply handler registrations and run DB migrations.
/// </summary>
public class SchedulerStartupHostedService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly HandlerRegistry _registry;
    private readonly Arc.Shared.Log.ILogger _logger;

    public SchedulerStartupHostedService(
        IServiceProvider serviceProvider,
        HandlerRegistry registry,
        Arc.Shared.Log.ILogger logger)
    {
        _serviceProvider = serviceProvider;
        _registry = registry;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        // Apply handler registrations
        var options = _serviceProvider.GetService<IOptions<HandlerRegistrationOptions>>();
        if (options?.Value?.Registrations != null)
        {
            foreach (var (type, handlerType) in options.Value.Registrations)
            {
                _registry.Register(type, handlerType);
                _logger.LogInfo($"Registered handler: {type} -> {handlerType.Name}");
            }
        }

        // Run migrations
        using var scope = _serviceProvider.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<ISchedulerDbFactory>();
        await dbFactory.EnsureMigrationAsync();
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
