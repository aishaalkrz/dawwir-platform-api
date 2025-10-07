// Services/SkillService.cs
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Lookups;
using PlatformJobsApi.Models; // <-- عندك الكيانات هنا
using PlatformJobsApi.Services.Interfaces;
using System;

namespace PlatformJobsApi.Services
{
    public class SkillService : ISkillService
    {
        private readonly PlatformJobsContext _context;
        public SkillService(PlatformJobsContext context) => _context = context;

        public async Task<List<SkillDto>> SearchAsync(string q, int take)
        {
            q = (q ?? string.Empty).Trim();
            var nq = q.ToLowerInvariant();

            var query = _context.Skills.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(s =>
                    s.SkillName.Contains(q) ||
                    s.SkillName.ToLower().Contains(nq));
            }

            return await query
                .OrderBy(s => s.SkillName)
                .Take(Math.Clamp(take, 1, 100))
                .Select(s => new SkillDto { SkillId = s.SkillId, SkillName = s.SkillName })
                .ToListAsync();
        }


        public async Task<List<SkillDto>> EnsureAsync(IEnumerable<string> names)
        {
            // 1) تنظيف وإزالة التكرارات (غير حسّاس لحالة الأحرف)
            var cleaned = names?
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
                ?? new List<string>();

            if (cleaned.Count == 0)
                return new List<SkillDto>();

            var lowerSet = cleaned
                .Select(n => n.ToLowerInvariant())
                .ToHashSet(StringComparer.Ordinal);

            // 2) الموجودة مسبقًا (case-insensitive عبر LOWER)
            var existing = await _context.Skills
                .Where(s => lowerSet.Contains(s.SkillName.ToLower()))
                .ToListAsync();

            var existingMap = existing.ToDictionary(
                s => s.SkillName.ToLowerInvariant(),
                s => s,
                StringComparer.Ordinal
            );

            // 3) المفقود لإنشائه
            var toCreate = new List<Skill>();
            foreach (var name in cleaned)
            {
                var key = name.ToLowerInvariant();
                if (!existingMap.ContainsKey(key))
                {
                    toCreate.Add(new Skill { SkillName = name });
                }
            }

            if (toCreate.Count > 0)
            {
                _context.Skills.AddRange(toCreate);
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    // في حال وجود قيد فريد على SkillName وسبق أن أنشأتها جهة أخرى تزامنياً
                    // نتجاهل الخطأ ونقرأ القيم من جديد.
                }
            }

            // 4) أعد القراءة لتجميع الكل (الموجود + المُضاف)
            var all = await _context.Skills
                .Where(s => lowerSet.Contains(s.SkillName.ToLower()))
                .AsNoTracking()
                .Select(s => new SkillDto { SkillId = s.SkillId, SkillName = s.SkillName })
                .ToListAsync();

            return all;
        }
    }
}
