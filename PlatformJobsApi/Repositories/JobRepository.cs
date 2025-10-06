using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlatformJobsApi.Repositories
{
    public class JobRepository : IJobRepository
    {
        private readonly PlatformJobsContext _context;

        public JobRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        // ---------- Create ----------
        public async Task<Job> AddJobAsync(Job job)
        {
            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();
            // تحميل الشركة للعرض فوراً
            await _context.Entry(job).Reference(j => j.Company).LoadAsync();
            return job;
        }

        // ---------- Read (basic, backward compatible) ----------
        public async Task<Job?> GetJobByIdAsync(int jobId)
        {
            return await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.JobId == jobId);
        }

        // ---------- Read (with includes toggles) ----------
        public async Task<Job?> GetJobByIdAsync(
            int jobId,
            bool includeCompany,
            bool includeCategories,
            bool includeSkills)
        {
            IQueryable<Job> q = _context.Jobs.AsQueryable();

            if (includeCompany) q = q.Include(j => j.Company);
            if (includeCategories) q = q.Include(j => j.Categories);
            if (includeSkills) q = q.Include(j => j.JobSkills).ThenInclude(js => js.Skill);

            return await q.FirstOrDefaultAsync(j => j.JobId == jobId);
        }

        public async Task<List<Job>> GetJobsByCompanyIdAsync(int companyId)
        {
            return await _context.Jobs
                .Where(j => j.CompanyId == companyId)
                .Include(j => j.Company)
                .ToListAsync();
        }

        // ---------- Update ----------
        public async Task UpdateJobAsync(Job job)
        {
            _context.Jobs.Update(job);
            await _context.SaveChangesAsync();
        }

        // ---------- Delete ----------
        public async Task DeleteJobAsync(Job job)
        {
            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
        }

        // ---------- Search ----------
        public async Task<List<Job>> SearchJobsAsync(JobSearchDto dto)
        {
            var query = _context.Jobs.Include(j => j.Company).AsQueryable();

            if (!string.IsNullOrWhiteSpace(dto.Keyword))
            {
                var kw = NormalizeArabic(dto.Keyword).Trim(); // ننظّف المُدخل
                if (!string.IsNullOrEmpty(kw))
                {
                    query = query.Where(j =>
                        j.Title != null &&
                        EF.Functions.Like(
                            EF.Functions.Collate(
                                // 🔽 ننظّف العنوان في SQL: نحذف الحركات/الشدة/التطويل ونوحّد بعض الحروف
                                j.Title
                                    .Replace("\u064B", "") // ً
                                    .Replace("\u064C", "") // ٌ
                                    .Replace("\u064D", "") // ٍ
                                    .Replace("\u064E", "") // َ
                                    .Replace("\u064F", "") // ُ
                                    .Replace("\u0650", "") // ِ
                                    .Replace("\u0651", "") // ّ (الشدة)
                                    .Replace("\u0652", "") // ْ
                                    .Replace("\u0670", "") // ٰ (ألف خنجرية)
                                    .Replace("\u0640", "") // ـ (تطويل)
                                                           // توحيد ألفات شائعة
                                    .Replace("\u0622", "\u0627") // آ -> ا
                                    .Replace("\u0623", "\u0627") // أ -> ا
                                    .Replace("\u0625", "\u0627") // إ -> ا
                                    .Replace("\u0671", "\u0627") // ٱ -> ا
                                                                 // توحيد ى -> ي (اختياري لكنه مفيد)
                                    .Replace("\u0649", "\u064A"),
                                "Arabic_100_CI_AI" // Collation يتجاهل التشكيل
                            ),
                            "%" + kw + "%"
                        )
                    );
                }
            }



            if (!string.IsNullOrWhiteSpace(dto.City))
            {
                var city = NormalizeArabic(dto.City).Trim();
                query = query.Where(j => j.LocationCity != null &&
                    EF.Functions.Collate(j.LocationCity, "Arabic_100_CI_AI") == city);
                // أو لو تفضل يحتوي:
                // query = query.Where(j => j.LocationCity != null &&
                //     EF.Functions.Like(EF.Functions.Collate(j.LocationCity, "Arabic_100_CI_AI"), "%" + city + "%"));
            }

            if (!string.IsNullOrWhiteSpace(dto.JobType))
                query = query.Where(j => j.JobType == dto.JobType);

            if (dto.MinSalary.HasValue)
                query = query.Where(j => j.SalaryMin >= dto.MinSalary.Value);

            if (dto.IsRemote.HasValue)
                query = query.Where(j => j.IsRemote == dto.IsRemote.Value);

            return await query.OrderByDescending(j => j.PostedAt).ToListAsync();
        }


        // ---------- Categories (many-to-many) ----------
        public async Task SetJobCategoriesAsync(int jobId, IEnumerable<int> categoryIds)
        {
            var job = await _context.Jobs
                .Include(j => j.Categories)
                .FirstOrDefaultAsync(j => j.JobId == jobId);

            if (job == null) throw new KeyNotFoundException($"Job {jobId} not found.");

            var incoming = categoryIds.Distinct().ToList();
            var existing = job.Categories.Select(c => c.CategoryId).ToList();

            // remove no longer selected
            var toRemove = job.Categories.Where(c => !incoming.Contains(c.CategoryId)).ToList();
            foreach (var cat in toRemove)
                job.Categories.Remove(cat);

            // add newly selected
            var toAddIds = incoming.Except(existing).ToList();
            if (toAddIds.Count > 0)
            {
                var cats = await _context.Set<JobCategory>()
                    .Where(c => toAddIds.Contains(c.CategoryId))
                    .ToListAsync();

                foreach (var cat in cats)
                    job.Categories.Add(cat);
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<Job>> GetLatestJobsAsync(int count)
        {
            return await _context.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .OrderByDescending(j => j.PostedAt)
                .Take(count)
                .ToListAsync();
        }

        // دالة صغيرة لتطبيع العربية: تلغي التشكيل/التطويل وتوحد بعض الحروف
        private static string NormalizeArabic(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s.Normalize(NormalizationForm.FormD))
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark || cat == UnicodeCategory.Format) continue; // يشيل الحركات (ومنها الشدة)
                switch (ch)
                {
                    case '\u0640': /* ـ */ continue;                // التطويل
                    case '\u0622': case '\u0623': case '\u0625': case '\u0671': sb.Append('\u0627'); break; // أ/إ/آ/ٱ → ا
                    case '\u0649': sb.Append('\u064A'); break;       // ى → ي
                    case '\u0629': sb.Append('\u0647'); break;       // ة → ه (اختياري)
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }


        public async Task SetJobSkillsAsync(int jobId, IEnumerable<JobSkillInputDto> inputs)
        {
            var incoming = inputs.ToList();
            var existing = await _context.JobSkills.Where(x => x.JobId == jobId).ToListAsync();

            var toDelete = existing.Where(e => !incoming.Any(i => i.SkillId == e.SkillId)).ToList();
            _context.JobSkills.RemoveRange(toDelete);

            foreach (var i in incoming)
            {
                var row = existing.FirstOrDefault(e => e.SkillId == i.SkillId);
                if (row is null)
                {
                    _context.JobSkills.Add(new JobSkill
                    {
                        JobId = jobId,
                        SkillId = i.SkillId,
                        RequiredProficiency = i.RequiredProficiency,
                        IsMandatory = i.IsMandatory
                    });
                }
                else
                {
                    row.RequiredProficiency = i.RequiredProficiency;
                    row.IsMandatory = i.IsMandatory;
                }
            }
            await _context.SaveChangesAsync();
        }

        public async Task<PagedResult<JobSummaryDto>> GetCompanyJobsPageAsync(int companyId, JobQuery q)
        {
            var query = _context.Jobs
                .AsNoTracking()
                .Where(j => j.CompanyId == companyId);

            // فلاتر
            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim();
                query = query.Where(j => j.Title.Contains(s));
            }
            if (!string.IsNullOrWhiteSpace(q.Status))
                query = query.Where(j => j.JobStatus == q.Status);
            if (!string.IsNullOrWhiteSpace(q.Type))
                query = query.Where(j => j.JobType == q.Type);
            if (!string.IsNullOrWhiteSpace(q.Level))
                query = query.Where(j => j.ExperienceLevel == q.Level);
            if (!string.IsNullOrWhiteSpace(q.City))
                query = query.Where(j => j.LocationCity == q.City);
            if (q.IsRemote.HasValue)
                query = query.Where(j => j.IsRemote == q.IsRemote.Value);

            // إجمالي قبل التقسيم
            var total = await query.CountAsync();

            // ترتيب
            query = q.Sort switch
            {
                "oldest" => query.OrderBy(j => j.PostedAt),
                "salaryDesc" => query.OrderByDescending(j => j.SalaryMax ?? j.SalaryMin ?? 0),
                "salaryAsc" => query.OrderBy(j => j.SalaryMin ?? j.SalaryMax ?? 0),
                _ => query.OrderByDescending(j => j.PostedAt) // newest
            };

            // ترقيم صفحات
            var page = q.Page <= 0 ? 1 : q.Page;
            var pageSize = (q.PageSize <= 0 || q.PageSize > 100) ? 20 : q.PageSize;

            // الإسقاط إلى DTO (مع OrdersCount اختياريًا)
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(j => new JobSummaryDto
                {
                    JobId = j.JobId,
                    Title = j.Title,
                    CompanyName = j.Company.CompanyName,
                    LocationCity = j.LocationCity,
                    JobType = j.JobType,
                    ExperienceLevel = j.ExperienceLevel,
                    JobStatus = j.JobStatus,
                    PostedAt = j.PostedAt,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    IsRemote = j.IsRemote,
                    OrdersCount = q.IncludeOrdersCount
                                       ? _context.Orders.Count(o => o.JobId == j.JobId)  // Subquery آمن
                                       : (int?)null
                })
                .ToListAsync();

            return new PagedResult<JobSummaryDto>(items, total, page, pageSize);
        }
        public async Task<int> ExpireJobsAsync(DateTime now)
        {
            return await _context.Jobs
                .Where(j =>
                    j.JobDeadline != null &&
                    j.JobDeadline < now &&
                    (j.JobStatus == "Open" || j.JobStatus == "Paused"))
                .ExecuteUpdateAsync(s => s.SetProperty(j => j.JobStatus, "Cancelled"));
        }

        public async Task<List<JobSummaryDto>> GetJobSummariesByIdsAsync(IEnumerable<int> ids)
        {
            var idList = ids?.Distinct().ToList() ?? new();
            if (idList.Count == 0) return new List<JobSummaryDto>();

            // نحافظ على ترتيب الإدخال
            var order = idList.Select((id, idx) => new { id, idx })
                              .ToDictionary(x => x.id, x => x.idx);

            var items = await _context.Jobs
                .AsNoTracking()
                .Where(j => idList.Contains(j.JobId))
                .Select(j => new JobSummaryDto
                {
                    JobId = j.JobId,
                    Title = j.Title,
                    CompanyName = j.Company.CompanyName,   // EF يترجمها Left Join في الـ projection
                    LocationCity = j.LocationCity!,
                    JobType = j.JobType,
                    ExperienceLevel = j.ExperienceLevel,
                    JobStatus = j.JobStatus,
                    PostedAt = j.PostedAt,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    IsRemote = j.IsRemote,
                    OrdersCount = _context.Orders.Count(o => o.JobId == j.JobId)
                })
                .ToListAsync();

            // نعيد الترتيب مثل ترتيب الـ IDs
            return items.OrderBy(x => order.TryGetValue(x.JobId, out var i) ? i : int.MaxValue).ToList();
        }


        public async Task<HashSet<int>> GetSavedJobIdsForUserAsync(int userId)
        {
            return (await _context.UserSavedJobs
                .Where(x => x.UserId == userId)
                .Select(x => x.JobId)
                .ToListAsync()).ToHashSet();
        }

        public async Task SaveJobForUserAsync(int userId, int jobId)
        {
            var exists = await _context.UserSavedJobs
                .AnyAsync(x => x.UserId == userId && x.JobId == jobId);
            if (!exists)
            {
                _context.UserSavedJobs.Add(new UserSavedJob { UserId = userId, JobId = jobId });
                await _context.SaveChangesAsync();
            }
        }

        public async Task UnsaveJobForUserAsync(int userId, int jobId)
        {
            var row = await _context.UserSavedJobs
                .FirstOrDefaultAsync(x => x.UserId == userId && x.JobId == jobId);
            if (row != null)
            {
                _context.UserSavedJobs.Remove(row);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Job>> GetJobsByIdsRawAsync(IEnumerable<int> ids)
        {
            var set = ids.Distinct().ToList();
            if (set.Count == 0) return new List<Job>();
            return await _context.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .Where(j => set.Contains(j.JobId))
                .ToListAsync();
        }

    }
}
