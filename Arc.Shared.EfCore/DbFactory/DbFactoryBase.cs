using Microsoft.EntityFrameworkCore;
using Arc.Shared.EfCore.UnitOfWork;
using System;
using System.Data.Common;
using System.Threading.Tasks;

namespace Arc.Shared.EfCore.DbFactory
{
    public abstract class DbFactoryBase<TUnitOfWork, TDbContext>
        where TUnitOfWork : class, IUnitOfWorkBase
        where TDbContext : DbContext
    {
        public async Task<ITransaction<TUnitOfWork>> UseTransactionAsync()
        {
            var transaction = new Transaction<TUnitOfWork, TDbContext>(
                this.CreateDbContext,
                this.CreateDbContextFromConnection,
                this.CreateUnitOfWorkFromTransaction);

            await transaction.BeginTransactionAsync();
            return transaction;
        }

        public abstract Task<TUnitOfWork> BeginUnitOfWorkAsync();

        public abstract Task SeedDataAsync();

        public abstract Task EnsureMigrationAsync();


        public abstract TDbContext CreateDbContext();

        public abstract TDbContext CreateDbContextFromConnection(DbConnection connection);

        public abstract TUnitOfWork CreateUnitOfWork(Func<TDbContext> createDbContext);

        public abstract TUnitOfWork CreateUnitOfWorkFromTransaction(DbTransaction transaction, Func<DbConnection, TDbContext> createDbContextFromConnection);
    }
}
