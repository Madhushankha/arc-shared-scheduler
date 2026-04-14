using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace Arc.Shared.EfCore.Repository
{
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly DbSet<T> _dbSet;
        private readonly DbContext _context;

        public Repository(DbContext context, DbSet<T> dbSet)
        {
            this._dbSet = dbSet;
            this._context = context;
        }

        public virtual IQueryable<T> GetAll() => _dbSet;

        public virtual T Insert(T entity)
        {
            return this._dbSet.Add(entity).Entity;
        }

        public virtual void Update(T entity)
        {
            this._dbSet.Attach(entity);
            this._context.Entry(entity).State = EntityState.Modified;
        }

        public virtual void Delete(T entity)
        {
            this._dbSet.Remove(entity);
        }
    }
}
