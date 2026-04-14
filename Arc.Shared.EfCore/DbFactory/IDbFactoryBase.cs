using Arc.Shared.EfCore.UnitOfWork;
using System.Threading.Tasks;

namespace Arc.Shared.EfCore.DbFactory
{
    public interface IDbFactoryBase<TUnitOfWork> where TUnitOfWork : class, IUnitOfWorkBase
    {
        /// <summary>
        /// Begin transaction
        /// </summary>
        /// <returns></returns>
        Task<ITransaction<TUnitOfWork>> UseTransactionAsync();

        /// <summary>
        /// Begin unit of work
        /// </summary>
        /// <returns></returns>
        Task<TUnitOfWork> BeginUnitOfWorkAsync();

        /// <summary>
        /// Seed you data
        /// </summary>
        /// <returns></returns>
        Task SeedDataAsync();

        /// <summary>
        /// Ensure migration
        /// </summary>
        /// <returns></returns>
        Task EnsureMigrationAsync();
    }
}
