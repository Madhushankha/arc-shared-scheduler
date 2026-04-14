using Arc.Shared.EfCore.DbFactory;
using Arc.Shared.Scheduler.Configuration;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Reflection;

namespace Arc.Shared.Scheduler.Infrastructure.Database;

public class SchedulerDbFactory : DbFactoryBase<ISchedulerUnitOfWork, SchedulerDbContext>, ISchedulerDbFactory
{
    private readonly SchedulerOptions _options;
    private readonly Arc.Shared.Log.ILogger _logger;

    public SchedulerDbFactory(SchedulerOptions options, Arc.Shared.Log.ILogger logger)
    {
        _options = options;
        _logger = logger;
    }

    public override SchedulerDbContext CreateDbContext()
    {
        var optionsBuilder = new DbContextOptionsBuilder<SchedulerDbContext>();
        optionsBuilder.UseNpgsql(_options.ConnectionString);
        return new SchedulerDbContext(optionsBuilder.Options);
    }

    public override SchedulerDbContext CreateDbContextFromConnection(DbConnection connection)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SchedulerDbContext>();
        optionsBuilder.UseNpgsql(connection);
        return new SchedulerDbContext(optionsBuilder.Options);
    }

    public override ISchedulerUnitOfWork CreateUnitOfWork(Func<SchedulerDbContext> createDbContext)
    {
        return new SchedulerUnitOfWork(createDbContext);
    }

    public override ISchedulerUnitOfWork CreateUnitOfWorkFromTransaction(
        DbTransaction transaction, Func<DbConnection, SchedulerDbContext> createFromConn)
    {
        return new SchedulerUnitOfWork(transaction, createFromConn);
    }

    public override async Task<ISchedulerUnitOfWork> BeginUnitOfWorkAsync()
    {
        return CreateUnitOfWork(CreateDbContext);
    }

    public override Task SeedDataAsync() => Task.CompletedTask;

    public override async Task EnsureMigrationAsync()
    {
        using var context = CreateDbContext();
        await context.Database.EnsureCreatedAsync();

        var assembly = Assembly.GetExecutingAssembly();
        var migrationFiles = assembly.GetManifestResourceNames()
            .Where(n => n.EndsWith(".sql"))
            .OrderBy(n => n)
            .ToList();

        foreach (var file in migrationFiles)
        {
            using var stream = assembly.GetManifestResourceStream(file);
            if (stream == null) continue;

            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync();

            try
            {
                await context.Database.ExecuteSqlRawAsync(sql);
                _logger.LogInfo($"Migration applied: {file}");
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Migration {file} skipped or partially applied: {ex.Message}");
            }
        }

        _logger.LogInfo("Database migration completed");

        // Try pg_cron if not using built-in cron service
        if (!_options.EnableCronService)
        {
            var pgCronEnabled = await TryEnablePgCronAsync(context);
            if (!pgCronEnabled)
            {
                _options.EnableCronService = true;
                _logger.LogWarning("pg_cron not available — auto-enabled ScheduleCronService as alternative");
            }
        }
        else
        {
            _logger.LogInfo("ScheduleCronService enabled via config (pg_cron skipped)");
        }
    }

    private async Task<bool> TryEnablePgCronAsync(SchedulerDbContext context)
    {
        try
        {
            await context.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS pg_cron");
            await context.Database.ExecuteSqlRawAsync("GRANT USAGE ON SCHEMA cron TO current_user");

            try { await context.Database.ExecuteSqlRawAsync("SELECT cron.unschedule('promote-ready')"); } catch { }
            try { await context.Database.ExecuteSqlRawAsync("SELECT cron.unschedule('recover-stuck')"); } catch { }

            await context.Database.ExecuteSqlRawAsync(
                "SELECT cron.schedule('promote-ready', '* * * * *', $$SELECT promote_to_ready()$$)");
            await context.Database.ExecuteSqlRawAsync(
                "SELECT cron.schedule('recover-stuck', '*/5 * * * *', $$SELECT recover_stuck_schedules()$$)");

            _logger.LogInfo("pg_cron enabled: promote-ready (1 min), recover-stuck (5 min)");
            return true;
        }
        catch
        {
            return false;
        }
    }
}
