using Arc.Shared.Scheduler.Infrastructure;
using Arc.Shared.Scheduler.Infrastructure.BackgroundServices;
using Arc.Shared.Scheduler.Infrastructure.Database;
using Arc.Shared.Scheduler.Services;
using Arc.Shared.Scheduler.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Arc.Shared.Scheduler.Configuration;

public static class SchedulerServiceCollectionExtensions
{
    /// <summary>
    /// Register Arc.Shared.Scheduler services, background workers, and database.
    /// </summary>
    public static IServiceCollection AddArcScheduler(
        this IServiceCollection services,
        Action<SchedulerOptions> configure)
    {
        var options = new SchedulerOptions();
        configure(options);

        services.AddSingleton(options);
        services.AddSingleton<HandlerRegistry>();

        // Database
        services.AddDbContext<SchedulerDbContext>(opts =>
            opts.UseNpgsql(options.ConnectionString));
        services.AddScoped<ISchedulerDbFactory, SchedulerDbFactory>();

        // Services
        services.AddScoped<ISchedulerService, SchedulerService>();
        services.AddScoped<ISchedulerStatsService, SchedulerStatsService>();

        // Cache
        services.AddMemoryCache();

        // Validation
        services.AddValidatorsFromAssemblyContaining<CreateScheduleRequestValidator>();

        // Startup (apply handler registrations + run migrations)
        services.AddHostedService<SchedulerStartupHostedService>();

        // Background services (3-layer scheduling)
        services.AddHostedService<ReadyStateService>();
        services.AddHostedService<FallbackPollingService>();

        // Layer 1: ScheduleCronService (alternative to pg_cron)
        // Always registered, but only runs if EnableCronService = true
        // Auto-enabled if pg_cron is not available on the database
        // Can be forced via env var: Scheduler__EnableCronService=true
        services.AddHostedService<ScheduleCronService>();

        return services;
    }

    /// <summary>
    /// Register an IScheduleHandler for a specific schedule type.
    /// When a schedule of this type fires, this handler will be called in-process.
    /// </summary>
    public static IServiceCollection AddScheduleHandler<THandler>(
        this IServiceCollection services,
        string type) where THandler : class, IScheduleHandler
    {
        services.AddScoped<THandler>();

        // We need to register the type mapping after the service provider is built.
        // Use a post-configuration approach: store registrations, apply them on first resolve.
        services.Configure<HandlerRegistrationOptions>(opts =>
            opts.Registrations.Add((type, typeof(THandler))));

        return services;
    }

    /// <summary>
    /// Optionally expose the SchedulesController API endpoints.
    /// Call this in addition to AddArcScheduler() if you want REST API access.
    /// </summary>
    public static IMvcBuilder AddArcSchedulerApi(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(Api.SchedulesController).Assembly);
        return builder;
    }

    /// <summary>
    /// Manually enable ScheduleCronService (alternative to pg_cron).
    /// Prefer using opts.EnableCronService = true in AddArcScheduler() instead.
    /// </summary>
    public static IServiceCollection AddArcSchedulerCronService(this IServiceCollection services)
    {
        services.AddHostedService<ScheduleCronService>();
        return services;
    }
}

/// <summary>
/// Internal options to collect handler registrations during DI setup.
/// </summary>
public class HandlerRegistrationOptions
{
    public List<(string Type, Type HandlerType)> Registrations { get; } = [];
}
