using Arc.Shared.Scheduler.Models.Entities;
using Arc.Shared.EfCore.Repository;
using Arc.Shared.EfCore.UnitOfWork;

namespace Arc.Shared.Scheduler.Infrastructure.Database;

public interface ISchedulerUnitOfWork : IUnitOfWorkBase
{
    IRepository<Schedule> Schedules { get; }
    IRepository<ScheduleExecution> ScheduleExecutions { get; }
}
