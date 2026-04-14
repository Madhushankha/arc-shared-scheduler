using Arc.Shared.EfCore.UnitOfWork;
using System;
using System.Threading.Tasks;

namespace Arc.Shared.EfCore.DbFactory
{
    public interface ITransaction<TUnitOfWork> : IDisposable
        where TUnitOfWork : class, IUnitOfWorkBase
    {
        Task CommitAsync();

        Task RollbackAsync();

        Task<TUnitOfWork> BeginUnitOfWorkAsync();
    }
}
