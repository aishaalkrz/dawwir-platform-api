using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Infrastructure;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using System;

namespace PlatformJobsApi.Repositories
{
    public class SkillRepository : ISkillRepository
    {
        private readonly PlatformJobsContext _context;
        public SkillRepository(PlatformJobsContext ctx) => _context = ctx;

        public Task<Skill?> GetByIdAsync(int id) =>
            _context.Skills.FirstOrDefaultAsync(s => s.SkillId == id);

        public Task<List<Skill>> GetByIdsAsync(IEnumerable<int> ids)
        {
            var set = ids.Distinct().ToList();
            return _context.Skills.Where(s => set.Contains(s.SkillId))
                              .OrderBy(s => s.SkillName)
                              .ToListAsync();
        }

        public Task<List<Skill>> SearchAsync(string q, int take = 20)
        {
            q = (q ?? "").Trim();
            return _context.Skills
                       .Where(s => q == "" || s.SkillName.Contains(q))
                       .OrderBy(s => s.SkillName)
                       .Take(take)
                       .ToListAsync();
        }

        public async Task<List<Skill>> EnsureAsync(List<string> rawNames)
        {
            var names = rawNames
                .Select(NameNormalizer.Canon)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (names.Count == 0) return new List<Skill>();

            var existing = await _context.Skills
                .Where(s => names.Contains(s.SkillName))
                .ToListAsync();

            var existSet = new HashSet<string>(
                existing.Select(e => e.SkillName),
                StringComparer.OrdinalIgnoreCase
            );

            var missing = names
                .Where(n => !existSet.Contains(n))
                .Select(n => new Skill { SkillName = n })
                .ToList();

            if (missing.Count > 0)
            {
                _context.Skills.AddRange(missing);
                try { await _context.SaveChangesAsync(); }
                catch
                {
                    // unique conflict: أعد التحميل
                }
            }

            return await _context.Skills
                .Where(s => names.Contains(s.SkillName))
                .OrderBy(s => s.SkillName)
                .ToListAsync();
        }
    }
}
