using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Arc.Shared.EfCore.UnitOfWork
{
    public interface IUnitOfWorkBase : IDisposable
    {
        Task SaveAsync();

        /// <summary>
        /// Execute raw SQL that returns mapped entities.
        /// Uses EF Core's FromSqlRaw with AsNoTracking — no change tracking conflicts.
        /// Example: await uow.ExecuteSqlReturningAsync&lt;Schedule&gt;("SELECT * FROM claim_schedule({0})", scheduleId);
        /// </summary>
        Task<List<T>> ExecuteSqlReturningAsync<T>(string sql, params object[] parameters) where T : class;
    }
}
