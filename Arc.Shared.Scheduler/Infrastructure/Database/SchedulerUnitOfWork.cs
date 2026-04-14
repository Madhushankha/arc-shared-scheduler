using Arc.Shared.Scheduler.Models.Entities;
using Arc.Shared.EfCore.Repository;
using Arc.Shared.EfCore.UnitOfWork;
using System.Data.Common;

namespace Arc.Shared.Scheduler.Infrastructure.Database;

public class SchedulerUnitOfWork : UnitOfWorkBase<SchedulerDbContext>, ISchedulerUnitOfWork
{
    public IRepository<Schedule> Schedules { get; }
    public IRepository<ScheduleExecution> ScheduleExecutions { get; }

    public SchedulerUnitOfWork(Func<SchedulerDbContext> createDbContext)
        : base(createDbContext)
    {
        Schedules = new Repository<Schedule>(Context, Context.Schedules);
        ScheduleExecutions = new Repository<ScheduleExecution>(Context, Context.ScheduleExecutions);
    }

    public SchedulerUnitOfWork(DbTransaction transaction, Func<DbConnection, SchedulerDbContext> createFromConn)
        : base(transaction, createFromConn)
    {
        Schedules = new Repository<Schedule>(Context, Context.Schedules);
        ScheduleExecutions = new Repository<ScheduleExecution>(Context, Context.ScheduleExecutions);
    }
}
