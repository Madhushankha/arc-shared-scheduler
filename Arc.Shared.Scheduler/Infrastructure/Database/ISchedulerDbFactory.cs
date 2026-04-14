using Arc.Shared.EfCore.DbFactory;

namespace Arc.Shared.Scheduler.Infrastructure.Database;

public interface ISchedulerDbFactory : IDbFactoryBase<ISchedulerUnitOfWork> { }
