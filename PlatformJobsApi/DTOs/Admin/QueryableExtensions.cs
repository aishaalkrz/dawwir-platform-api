using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace PlatformJobsApi.DTOs.Admin
{
    public static class QueryableExtensions
    {
        public static IQueryable<T> ApplyDateRange<T>(
     this IQueryable<T> query,
     Func<T, DateTimeOffset> selector,
     DateTimeOffset? from, DateTimeOffset? toExclusive)
        {
            if (from.HasValue) query = query.Where(x => selector(x) >= from.Value);
            if (toExclusive.HasValue) query = query.Where(x => selector(x) < toExclusive.Value);
            return query;
        }



        public static async Task<(List<T> items, int total)> ToPagedAsync<T>(
            this IQueryable<T> query, int pageNumber, int pageSize, CancellationToken ct = default)
        {
            var total = await query.CountAsync(ct);
            var items = await query.Skip(Math.Max(0, (pageNumber - 1) * pageSize))
                                   .Take(Math.Clamp(pageSize, 1, 200))
                                   .ToListAsync(ct);
            return (items, total);
        }

        // فرز ديناميكي بسيط: SortBy = "created_at" → نحولها لخاصية
        public static IOrderedQueryable<T> OrderByDynamic<T>(
            this IQueryable<T> query, string property, bool desc)
        {
            var param = Expression.Parameter(typeof(T), "x");
            var prop = Expression.PropertyOrField(param, property);
            var lambda = Expression.Lambda(prop, param);

            var method = desc ? "OrderByDescending" : "OrderBy";
            var call = Expression.Call(typeof(Queryable), method,
                new[] { typeof(T), prop.Type }, query.Expression, Expression.Quote(lambda));
            return (IOrderedQueryable<T>)query.Provider.CreateQuery<T>(call);
        }

        public static IOrderedQueryable<T> ThenByDynamic<T>(
            this IOrderedQueryable<T> query, string property, bool desc)
        {
            var param = Expression.Parameter(typeof(T), "x");
            var prop = Expression.PropertyOrField(param, property);
            var lambda = Expression.Lambda(prop, param);

            var method = desc ? "ThenByDescending" : "ThenBy";
            var call = Expression.Call(typeof(Queryable), method,
                new[] { typeof(T), prop.Type }, query.Expression, Expression.Quote(lambda));
            return (IOrderedQueryable<T>)query.Provider.CreateQuery<T>(call);
        }
    }

}