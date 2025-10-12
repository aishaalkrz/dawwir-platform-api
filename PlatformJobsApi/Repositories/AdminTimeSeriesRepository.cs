using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminTimeSeriesRepository : IAdminTimeSeriesRepository
    {
        private readonly PlatformJobsContext _db;
        public AdminTimeSeriesRepository(PlatformJobsContext db) => _db = db;

        public async Task<AdminTimeSeriesResponse> GetLastNDaysAsync(int days, CancellationToken ct = default)
        {
            days = Math.Clamp(days, 1, 90);
            var todayUtc = DateTime.UtcNow.Date;
            var sinceUtc = todayUtc.AddDays(-(days - 1)); // شامل

            // helper: يضمن سلسلة كاملة بالأيام حتى لو صفر
            static List<TimeSeriesPoint> FillDays(DateTime since, int days, Dictionary<int, int> byDayIdx)
            {
                var list = new List<TimeSeriesPoint>(days);
                for (int i = 0; i < days; i++)
                {
                    var d = since.AddDays(i);
                    var c = byDayIdx.TryGetValue(i, out var v) ? v : 0;
                    list.Add(new TimeSeriesPoint(d, c));
                }
                return list;
            }

            // SQL-friendly grouping: DateDiffDay من baseDate
            var baseDate = sinceUtc;

            var usersGrouped = await _db.Users.AsNoTracking()
         .Where(u => u.CreatedAt >= sinceUtc)
         .GroupBy(u => EF.Functions.DateDiffDay(baseDate, u.CreatedAt))
         .Select(g => new { Day = g.Key, Count = g.Count() })
         .ToListAsync(ct);

            var jobsGrouped = await _db.Jobs.AsNoTracking()
                .Where(j => j.PostedAt >= sinceUtc)
                .GroupBy(j => EF.Functions.DateDiffDay(baseDate, j.PostedAt))
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            // SubmittedAt = DateTimeOffset
            var ordersGrouped = await _db.Orders.AsNoTracking()
                .Where(o => o.SubmittedAt >= new DateTimeOffset(sinceUtc, TimeSpan.Zero))
                .GroupBy(o => EF.Functions.DateDiffDay(baseDate, o.SubmittedAt))
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync(ct);


            var users = FillDays(sinceUtc, days, usersGrouped.ToDictionary(x => x.Day, x => x.Count));
            var jobs = FillDays(sinceUtc, days, jobsGrouped.ToDictionary(x => x.Day, x => x.Count));
            var orders = FillDays(sinceUtc, days, ordersGrouped.ToDictionary(x => x.Day, x => x.Count));

            return new AdminTimeSeriesResponse(users, jobs, orders);
        }
    }
}
