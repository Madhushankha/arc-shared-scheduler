using System.Linq;

namespace Arc.Shared.EfCore.Repository
{
    public interface IRepository<T> where T : class
    {
        /// <summary>
        /// Get all items as IQueryable<typeparamref name="T"/> 
        /// </summary>
        /// <returns></returns>
        IQueryable<T> GetAll();

        /// <summary>
        /// Insert new entity into database
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        T Insert(T entity);

        /// <summary>
        /// Update existing entity in database
        /// </summary>
        /// <param name="entity"></param>
        void Update(T entity);

        /// <summary>
        /// Delete entity from database
        /// </summary>
        /// <param name="entity"></param>
        void Delete(T entity);
    }
}
