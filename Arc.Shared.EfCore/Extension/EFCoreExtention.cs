using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Linq;
using System.Linq.Expressions;

namespace Arc.Shared.EfCore.Extension
{
    public static class EFCoreExtention
    {
        public static IIncludableQueryable<TEntity, TProperty> IncludeEntity<TEntity, TProperty>(
            this IQueryable<TEntity> source, Expression<Func<TEntity, TProperty>> navigationProperty)
            where TEntity : class
        {
            return source.Include(navigationProperty);
        }

        public static IIncludableQueryable<TEntity, TProperty> ThenIncludeEntity<TEntity, TPreviousProperty, TProperty>(
            this IIncludableQueryable<TEntity, TPreviousProperty> source, Expression<Func<TPreviousProperty, TProperty>> navigationProperty)
            where TEntity : class
        {
            return source.ThenInclude(navigationProperty);
        }
    }
}
