using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;

namespace Arc.Shared.EfCore.UnitOfWork
{
    public abstract class UnitOfWorkBase<TDbContext> : IUnitOfWorkBase where TDbContext : DbContext
    {
        protected readonly TDbContext Context;

        protected UnitOfWorkBase(DbTransaction transaction, Func<DbConnection, TDbContext> createDbContextFromConnection)
        {
            Context = createDbContextFromConnection(transaction.Connection);
            Context.Database.UseTransaction(transaction);
        }

        protected UnitOfWorkBase(Func<TDbContext> createDbContext)
        {
            Context = createDbContext();
        }

        public async Task<int> ExecuteSqlAsync(string sql)
        {
            return await this.Context.Database.ExecuteSqlRawAsync(sql);
        }

        public Task<int> ExecuteSqlAsync(string sql, IDataParameter[] parameters)
        {
            if (parameters != null)
            {
                foreach (IDataParameter para in parameters)
                {
                    if (para.Value == null)
                    {
                        para.Value = DBNull.Value;
                    }
                }
            }

            return this.Context.Database.ExecuteSqlRawAsync(sql, parameters);
        }

        public async Task SaveAsync()
        {
            await this.Context.SaveChangesAsync();
        }

        /// <summary>
        /// Execute raw SQL that returns mapped entities.
        /// Uses EF Core's FromSqlRaw with AsNoTracking — no change tracking conflicts.
        /// Works with UPDATE...RETURNING *, PG functions, or any raw SELECT.
        /// T must be a registered entity in the DbContext.
        /// </summary>
        public async Task<List<T>> ExecuteSqlReturningAsync<T>(string sql, params object[] parameters) where T : class
        {
            return await this.Context.Set<T>().FromSqlRaw(sql, parameters).AsNoTracking().ToListAsync();
        }

        private bool disposedValue = false;

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    this.Context.Dispose();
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
