using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Infrastructure;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using System;

namespace PlatformJobsApi.Repositories
{
    public class JobCategoryRepository : IJobCategoryRepository
    {
        private readonly PlatformJobsContext _ctx;
        public JobCategoryRepository(PlatformJobsContext ctx) => _ctx = ctx;

        public Task<List<JobCategory>> GetAllAsync() =>
            _ctx.JobCategories.OrderBy(c => c.CategoryName).ToListAsync();

        public Task<JobCategory?> GetByIdAsync(int id) =>
            _ctx.JobCategories.FirstOrDefaultAsync(c => c.CategoryId == id);

        public Task<List<JobCategory>> GetByIdsAsync(IEnumerable<int> ids)
        {
            var set = ids.Distinct().ToList();
            return _ctx.JobCategories.Where(c => set.Contains(c.CategoryId))
                                     .OrderBy(c => c.CategoryName)
                                     .ToListAsync();
        }

        public Task<List<JobCategory>> SearchAsync(string q, int take = 20)
        {
            q = (q ?? "").Trim();
            return _ctx.JobCategories
                       .Where(c => q == "" || c.CategoryName.Contains(q))
                       .OrderBy(c => c.CategoryName)
                       .Take(take)
                       .ToListAsync();
        }

        public async Task<List<JobCategory>> EnsureAsync(List<string> rawNames)
        {
            var names = rawNames
                .Select(NameNormalizer.Canon)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (names.Count == 0) return new List<JobCategory>();

            // الموجود
            var existing = await _ctx.JobCategories
                .Where(c => names.Contains(c.CategoryName))
                .ToListAsync();

            var existSet = new HashSet<string>(
                existing.Select(e => e.CategoryName),
                StringComparer.OrdinalIgnoreCase
            );

            // المفقود
            var missing = names
                .Where(n => !existSet.Contains(n))
                .Select(n => new JobCategory { CategoryName = n })
                .ToList();

            if (missing.Count > 0)
            {
                _ctx.JobCategories.AddRange(missing);
                try { await _ctx.SaveChangesAsync(); }
                catch
                {
                    // في حال unique index race: أعد التحميل
                }
            }

            // أعد التحميل شاملًا الكل
            return await _ctx.JobCategories
                .Where(c => names.Contains(c.CategoryName))
                .OrderBy(c => c.CategoryName)
                .ToListAsync();
        }
    }

    
}
