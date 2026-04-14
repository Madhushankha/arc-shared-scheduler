using Arc.Shared.Scheduler.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arc.Shared.Scheduler.Infrastructure.Database;

public class SchedulerDbContext : DbContext
{
    public DbSet<Schedule> Schedules { get; set; } = null!;
    public DbSet<ScheduleExecution> ScheduleExecutions { get; set; } = null!;

    public SchedulerDbContext(DbContextOptions<SchedulerDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Schedule>(e =>
        {
            e.ToTable("schedules");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasColumnName("id");
            e.Property(s => s.System).HasColumnName("system").HasMaxLength(64).IsRequired();
            e.Property(s => s.Type).HasColumnName("type").HasMaxLength(128).IsRequired();
            e.Property(s => s.Status).HasColumnName("status").IsRequired();
            e.Property(s => s.CorrelationId).HasColumnName("correlation_id").HasMaxLength(256).IsRequired();
            e.Property(s => s.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(512).IsRequired();
            e.Property(s => s.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
            e.Property(s => s.TriggerAt).HasColumnName("trigger_at").IsRequired();
            e.Property(s => s.ExpiresAt).HasColumnName("expires_at");
            e.Property(s => s.RecurrenceExpression).HasColumnName("recurrence_expression").HasMaxLength(128);
            e.Property(s => s.RetryCount).HasColumnName("retry_count");
            e.Property(s => s.MaxRetries).HasColumnName("max_retries");
            e.Property(s => s.LastFiredAt).HasColumnName("last_fired_at");
            e.Property(s => s.NextTriggerAt).HasColumnName("next_trigger_at");
            e.Property(s => s.CreatedAt).HasColumnName("created_at");
            e.Property(s => s.UpdatedAt).HasColumnName("updated_at");
            e.Property(s => s.Version).HasColumnName("version").IsConcurrencyToken();

            e.HasIndex(s => s.IdempotencyKey).IsUnique();
            e.HasIndex(s => new { s.System, s.Type });
            e.HasIndex(s => s.CorrelationId);
            e.HasIndex(s => s.CreatedAt);
            e.HasIndex(s => new { s.Status, s.NextTriggerAt })
                .HasFilter("status IN (1, 7)");
        });

        modelBuilder.Entity<ScheduleExecution>(e =>
        {
            e.ToTable("schedule_executions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ScheduleId).HasColumnName("schedule_id").IsRequired();
            e.Property(x => x.ExecutionNumber).HasColumnName("execution_number");
            e.Property(x => x.Outcome).HasColumnName("outcome");
            e.Property(x => x.ExecutedAt).HasColumnName("executed_at");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");
            e.Property(x => x.DurationMs).HasColumnName("duration_ms");
            e.Property(x => x.TriggerSource).HasColumnName("trigger_source").HasMaxLength(50);
            e.Property(x => x.ErrorMessage).HasColumnName("error_message");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasOne(x => x.Schedule)
                .WithMany(s => s.Executions)
                .HasForeignKey(x => x.ScheduleId);

            e.HasIndex(x => x.ScheduleId);
            e.HasIndex(x => x.ExecutedAt);
        });
    }
}
