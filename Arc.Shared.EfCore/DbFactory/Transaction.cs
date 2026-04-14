using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Arc.Shared.EfCore.UnitOfWork;
using System;
using System.Data.Common;
using System.Threading.Tasks;

namespace Arc.Shared.EfCore.DbFactory
{
    public class Transaction<TUnitOfWork, TDbContext> : ITransaction<TUnitOfWork>
            where TUnitOfWork : class, IUnitOfWorkBase
            where TDbContext : DbContext, IDisposable
    {
        private IDbContextTransaction _transaction = null;
        private readonly DbContext _internalContext;
        private readonly Func<DbConnection, TDbContext> _createDbContext;
        private readonly Func<DbTransaction, Func<DbConnection, TDbContext>, TUnitOfWork> _createUnitOfWork;

        internal Transaction(
            Func<TDbContext> createOwnerContext,
            Func<DbConnection, TDbContext> createDbContextFromConnection,
            Func<DbTransaction, Func<DbConnection, TDbContext>, TUnitOfWork> createUnitOfWork
        )
        {
            this._createDbContext = createDbContextFromConnection;
            this._createUnitOfWork = createUnitOfWork;
            this._internalContext = createOwnerContext();
        }

        internal async Task BeginTransactionAsync()
        {
            if (this._transaction != null)
            {
                throw new InvalidOperationException("A transaction has already begun.");
            }
            this._transaction = await this._internalContext.Database.BeginTransactionAsync();
        }

        public Task<TUnitOfWork> BeginUnitOfWorkAsync()
        {
            var dbTrans = this._transaction.GetDbTransaction();
            var unitOfWork = this._createUnitOfWork(dbTrans, this._createDbContext);
            return Task.FromResult(unitOfWork);
        }

        public Task CommitAsync()
        {
            this._transaction.Commit();
            return Task.CompletedTask;
        }

        public Task RollbackAsync()
        {
            this._transaction.Rollback();
            return Task.CompletedTask;
        }

        private bool disposedValue = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    this._transaction.Dispose();
                }

                disposedValue = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }
    }
}
